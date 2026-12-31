using System.Collections;
using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Infrastructure;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Localization;
using HangRuiBendApp.Modules.Bending.ViewModels;

var failures = 0;

Run("TubePathCalculator_UShape_EqualLegs", () =>
{
    var total = 1200.0;
    var radius = 60.0;
    var arc = Math.PI * radius;
    var leg = (total - arc) / 2.0;
    var recipe = new BendRecipe
    {
        TotalLength = total,
        TubeDiameter = 25,
        BendRadius = radius,
        BendArcLength = arc,
        LegLength = leg,
        Steps = new List<BendProcessStep>
        {
            new() { StepNo = 1, SegmentLength = leg, BendAngle = 180, ToolRadius = radius },
            new() { StepNo = 2, SegmentLength = leg, BendAngle = 0, ToolRadius = radius }
        }
    };

    var result = new TubePathCalculator().Calculate(recipe, 1.0);
    var points = result.Points;

    AssertClose(total, result.TotalLength, 1e-6, "路径总长");
    AssertClose(leg, points[1].X - points[0].X, 1e-6, "第一腿长度");
    var arcEnd = points.Last(point => point.Label == "Bend Arc 1");
    AssertClose(leg, Math.Abs(points[^1].X - arcEnd.X), 1e-6, "第二腿长度");
});

Run("BendCompensation_Formula", () =>
{
    var result = new BendCompensationService().Calculate(new BendCompensationRequest
    {
        D1 = 100,
        D2 = 101,
        MeasurementSpan = 100,
        BendRadius = 50
    });

    var expectedRadians = Math.Atan(0.01);
    AssertTrue(result.IsSuccess, "补偿计算应成功");
    AssertClose(expectedRadians, result.AngleCompensationRadians, 1e-9, "角度补偿");
    AssertClose(50 * expectedRadians, result.ExtraPushLength, 1e-9, "推弯补偿长度");
});

Run("BendCompensation_InvalidSpan", () =>
{
    var result = new BendCompensationService().Calculate(new BendCompensationRequest
    {
        D1 = 100,
        D2 = 101,
        MeasurementSpan = 0,
        BendRadius = 50
    });

    AssertTrue(!result.IsSuccess, "测量间距为0应失败");
});

Run("TranslationFile_NoDuplicateKeys", () =>
{
    var jsonPath = Path.Combine(AppContext.BaseDirectory, "zh-CN.json");
    var json = File.ReadAllText(jsonPath);
    var result = TranslationValidator.Validate(json);
    AssertTrue(
        result.IsValid,
        $"翻译文件不应有重复Key：strings=[{string.Join(", ", result.DuplicateStringKeys)}], " +
        $"templates=[{string.Join(", ", result.DuplicateTemplateKeys)}], " +
        $"glossary=[{string.Join(", ", result.DuplicateGlossaryKeys)}]");
});

Run("TranslationValidator_DetectsDuplicates", () =>
{
    const string json = """
    {
      "strings": { "A": "A1", "A": "A2" },
      "templates": [],
      "glossary": { "B": "B1" }
    }
    """;

    var result = TranslationValidator.Validate(json);
    AssertTrue(!result.IsValid, "重复Key应被检出");
    AssertTrue(result.DuplicateStringKeys.Contains("A"), "应检出字符串重复Key A");
});

Run("LimitSettings_SaveAndApply", () =>
{
    var path = Path.Combine(Path.GetTempPath(), "hangrui-limits-" + Guid.NewGuid().ToString("N") + ".json");
    try
    {
        var service = new JsonLimitSettingsService(path);
        var reference = service.Settings;
        service.Save(new MachineLimitSettings
        {
            MaxPressure = 30,
            MaxY1Position = 450,
            MaxXPosition = 1500,
            MaxBendAngle = 170,
            MaxAngleDeviation = 8
        });

        AssertTrue(ReferenceEquals(reference, service.Settings), "Settings 引用应保持不变以便立即生效");
        AssertTrue(File.Exists(path), "limits.json 应被写入");
        AssertTrue(service.Settings.MaxPressure == 30, "最大压力应立即生效");
        AssertTrue(service.Settings.MaxXPosition == 1500, "X 最大位置应立即生效");

        var reloaded = new JsonLimitSettingsService(path);
        AssertTrue(reloaded.Settings.MaxPressure == 30, "重新加载应读到已保存的最大压力");
        AssertTrue(reloaded.Settings.MaxAngleDeviation == 8, "重新加载应读到已保存的最大角度偏差");
    }
    finally
    {
        if (File.Exists(path)) File.Delete(path);
    }
});

Run("PlcService_SplitsReadByPduLimit", () =>
{
    var method = typeof(PlcService).GetMethod("SplitByRequestSize", BindingFlags.Static | BindingFlags.NonPublic);
    AssertTrue(method is not null, "应存在分块方法");

    var tags = Enumerable.Range(0, 30)
        .Select(i => new TagDescriptor { Name = $"T{i}", Address = $"DB12.DBX{i % 8}.0", DataType = TagDataType.Bit })
        .ToList();

    var chunks = (IList)method!.Invoke(null, new object[] { tags })!;
    var total = 0;
    foreach (var chunk in chunks)
    {
        var list = (IList)chunk;
        total += list.Count;
        AssertTrue(list.Count > 0 && list.Count < tags.Count, "30点应被拆成多块");
        var bytes = list.Cast<TagDescriptor>().Sum(t => 48 + Estimate(t.DataType));
        AssertTrue(bytes <= 900, $"每块请求字节应不超过预算，实际 {bytes}");
    }
    AssertTrue(total == tags.Count, "分块后点位总数应保持一致");
    AssertTrue(chunks.Count >= 2, "30点按52字节/点约1560字节，应至少拆成2块");

    var big = Enumerable.Range(0, 304)
        .Select(i => new TagDescriptor { Name = $"B{i}", Address = $"DB1.DBX{i % 8}.0", DataType = TagDataType.Bit })
        .ToList();
    var bigChunks = (IList)method.Invoke(null, new object[] { big })!;
    AssertTrue(bigChunks.Count >= 15, "304点分组应拆成足够多的块");
    AssertTrue(bigChunks.Cast<object>().Sum(c => ((IList)c).Count) == big.Count, "大分组分块后总数应一致");

    static int Estimate(TagDataType t) => t switch
    {
        TagDataType.Bit or TagDataType.Byte => 1,
        TagDataType.Word or TagDataType.Int => 2,
        TagDataType.LReal => 8,
        _ => 4
    };
});

Run("FontSizeService_MinFontSize", () =>
{
    var path = Path.Combine(Path.GetTempPath(), "hangrui-font-" + Guid.NewGuid().ToString("N") + ".json");
    try
    {
        var service = new FontSizeService(path);
        AssertTrue(service.MinFontSize == 13, "默认最小字号应为 13");
        AssertTrue(service.FontSizeOptions.Count == 2 && service.FontSizeOptions[0] == 13 && service.FontSizeOptions[1] == 15,
            "字号选项应为 13 与 15");
        var changed = 0;
        service.FontSizeChanged += (_, _) => changed++;

        service.SetMinFontSize(15);
        AssertTrue(service.MinFontSize == 15, "切换到 15 应生效");
        AssertTrue(changed == 1, "切换应触发事件");
        service.SetMinFontSize(15);
        AssertTrue(changed == 1, "重复设置不应重复触发");
        service.SetMinFontSize(99);
        AssertTrue(service.MinFontSize == 15, "非法字号应被忽略");

        var reloaded = new FontSizeService(path);
        AssertTrue(reloaded.MinFontSize == 15, "重新加载应读到已保存的 15");
    }
    finally
    {
        if (File.Exists(path)) File.Delete(path);
    }
});

Run("LimitSettings_SupportsDoubleValues", () =>
{
    var path = Path.Combine(Path.GetTempPath(), "hangrui-limits-float-" + Guid.NewGuid().ToString("N") + ".json");
    try
    {
        var service = new JsonLimitSettingsService(path);
        service.Save(new MachineLimitSettings
        {
            MaxPressure = 25.5,
            MaxY1Position = 500.25,
            MaxXPosition = 1200.75,
            MaxBendAngle = 179.5,
            MaxAngleDeviation = 10.125
        });

        var raw = File.ReadAllText(path);
        AssertTrue(raw.Contains("25.5", StringComparison.Ordinal), "JSON 应保留浮点小数");
        AssertTrue(raw.Contains("10.125", StringComparison.Ordinal), "JSON 应保留三位小数");

        var reloaded = new JsonLimitSettingsService(path);
        AssertTrue(Math.Abs(reloaded.Settings.MaxPressure - 25.5) < 1e-9, "最大压力浮点值应无损重载");
        AssertTrue(Math.Abs(reloaded.Settings.MaxY1Position - 500.25) < 1e-9, "Y1 最大位置浮点值应无损重载");
        AssertTrue(Math.Abs(reloaded.Settings.MaxXPosition - 1200.75) < 1e-9, "X 最大位置浮点值应无损重载");
        AssertTrue(Math.Abs(reloaded.Settings.MaxBendAngle - 179.5) < 1e-9, "最大弯曲角度浮点值应无损重载");
        AssertTrue(Math.Abs(reloaded.Settings.MaxAngleDeviation - 10.125) < 1e-9, "最大角度偏差浮点值应无损重载");
    }
    finally
    {
        if (File.Exists(path)) File.Delete(path);
    }
});

Run("LocalizationService_DefaultLanguageIsEnglish", () =>
{
    var path = Path.Combine(Path.GetTempPath(), "hangrui-ui-default-" + Guid.NewGuid().ToString("N") + ".json");
    try
    {
        var service = new LocalizationService(path);
        AssertTrue(service.CurrentLanguage == "en-US", "无配置文件时默认语言应为 en-US");
        AssertTrue(service.IsEnglish, "默认应处于英文界面");
        AssertTrue(service.Languages[0].Code == "en-US", "主语言应排在语言列表首位");
        AssertTrue(service.Translate("Start Cycle") == "Start Cycle", "英文界面下英文源文本应原样显示");
        AssertTrue(service.TranslateMessage("User admin logged in.") == "User admin logged in.", "英文界面下消息应原样显示");
    }
    finally
    {
        if (File.Exists(path)) File.Delete(path);
    }
});

Run("LocalizationService_ChineseTranslatesEnglishSource", () =>
{
    var path = Path.Combine(Path.GetTempPath(), "hangrui-ui-" + Guid.NewGuid().ToString("N") + ".json");
    try
    {
        var service = new LocalizationService(path);
        AssertTrue(service.Translate("Start Cycle") == "Start Cycle", "英文模式不翻译");

        service.SetLanguage("zh-CN");
        AssertTrue(!service.IsEnglish, "切换后应处于中文界面");
        AssertTrue(service.Translate("Start Cycle") == "开始生产", "中文界面应把英文源译为中文");
        AssertTrue(service.Translate("Recipe Settings") == "零件参数", "导航文本应译为中文");
        AssertTrue(!service.Translate("Startup").Contains("上升", StringComparison.Ordinal), "词汇表短词不应误嵌入单词内部");

        var userLog = service.TranslateMessage("User 管理员 logged in.");
        AssertTrue(userLog == "用户 管理员 登录成功。", "中文界面应按模板翻译并保留用户名参数");
        var recipeLog = service.TranslateMessage("Recipe \"Push Bending-Q235\" added to the database.");
        AssertTrue(recipeLog.Contains("配方", StringComparison.Ordinal), "中文界面应翻译配方日志骨架");
        AssertTrue(recipeLog.Contains("Push Bending-Q235", StringComparison.Ordinal), "配方名参数应原样保留");

        service.SetLanguage("en-US");
        AssertTrue(service.Translate("Start Cycle") == "Start Cycle", "切回英文应恢复英文源显示");
    }
    finally
    {
        if (File.Exists(path)) File.Delete(path);
    }
});

Run("PasswordHasher_Verify", () =>
{
    var hasher = new PasswordHasher();
    var (hash, salt) = hasher.Hash("123456");

    AssertTrue(!string.IsNullOrWhiteSpace(hash), "哈希不应为空");
    AssertTrue(!string.IsNullOrWhiteSpace(salt), "盐不应为空");
    AssertTrue(hasher.Verify("123456", hash, salt), "正确密码应验证通过");
    AssertTrue(!hasher.Verify("654321", hash, salt), "错误密码应验证失败");

    var second = hasher.Hash("123456");
    AssertTrue(second.Salt != salt, "相同密码应使用不同盐");
});

Run("DatabaseMigration_PlaintextPasswordToHash", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "hangrui-migration-test-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
        var databasePath = Path.Combine(root, "hangrui.db");
        using (var database = new LocalDatabase(databasePath))
        {
            database.SaveUsers(new[]
            {
                new UserEntity
                {
                    UserName = "admin",
                    DisplayName = "管理员",
                    Password = "123456",
                    Role = "Administrator",
                    IsEnabled = true
                }
            });
            database.SaveRecipes(new[]
            {
                new RecipeEntity
                {
                    Id = "recipe-old",
                    Name = "旧配方",
                    PayloadJson = "{}",
                    PushStrokeCompensation = 1.25,
                    PushBendingCompensation = 0,
                    CompensationCalculatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                }
            });

            var migrated = new DatabaseMigrationService(database).Migrate();
            AssertTrue(migrated, "应执行迁移");

            var user = database.GetUsers().Single(item => item.UserName == "admin");
            var recipe = database.GetRecipes().Single(item => item.Id == "recipe-old");
            AssertTrue(database.GetSchemaVersion() >= 3, "结构版本应升级到3");
            AssertTrue(string.IsNullOrWhiteSpace(user.Password), "明文密码应被清空");
            AssertTrue(!string.IsNullOrWhiteSpace(user.PasswordHash), "应生成密码哈希");
            AssertTrue(!string.IsNullOrWhiteSpace(user.PasswordSalt), "应生成密码盐");
            AssertClose(1.25, recipe.PushBendingCompensation, 1e-6, "旧补偿值应迁移到新字段");
        }

        using var authDatabase = new LocalDatabase(databasePath);
        var auth = new AuthService(authDatabase, Path.Combine(root, "users.json"));
        AssertTrue(auth.Login("admin", "123456"), "迁移后原密码应可登录");
        AssertTrue(!auth.Login("admin", "wrong"), "错误密码应登录失败");
    }
    finally
    {
        DeleteDirectoryWithRetry(root);
    }
});

Run("PermissionPolicy_RoleRules", () =>
{
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Operator, ViewNames.RecipeManagement) == false, "操作员不能访问配方管理");
    AssertTrue(PermissionPolicy.CanManageUsers(UserRole.Operator) == false, "操作员不能管理用户");
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Operator, ViewNames.SystemSettings) == false, "操作员不能访问系统设置");
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Engineer, ViewNames.RecipeManagement), "工程师可以访问配方管理");
    AssertTrue(PermissionPolicy.CanManageUsers(UserRole.Engineer) == false, "工程师不能管理用户");
    AssertTrue(PermissionPolicy.CanManageUsers(UserRole.Administrator), "管理员可以管理用户");
    AssertTrue(PermissionPolicy.CanAccessView(null, ViewNames.SystemSettings) == false, "未登录不能访问受限页面");
    AssertTrue(PermissionPolicy.CanSeeNavigationItem(null, ViewNames.SystemSettings), "未登录仍显示导航项");
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Operator, ViewNames.LogManagement) == false, "操作员不能访问日志管理");
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Engineer, ViewNames.LogManagement), "工程师可以访问日志管理");
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Administrator, ViewNames.LogManagement), "管理员可以访问日志管理");
    AssertTrue(PermissionPolicy.CanViewLogs(UserRole.Engineer) && PermissionPolicy.CanViewLogs(UserRole.Administrator), "日志查看权限");
    AssertTrue(PermissionPolicy.CanViewLogs(UserRole.Operator) == false, "操作员无日志查看权限");
});

Run("UserAccount_RoleTextAndStatusText", () =>
{
    AssertTrue(new UserAccount { Role = UserRole.Administrator }.RoleText == "Administrator", "管理员显示文本");
    AssertTrue(new UserAccount { Role = UserRole.Engineer }.RoleText == "Engineer", "工程师显示文本");
    AssertTrue(new UserAccount { Role = UserRole.Operator }.RoleText == "Operator", "操作员显示文本");
    AssertTrue(new UserAccount { IsEnabled = true }.StatusText == "Enable", "启用状态文本");
    AssertTrue(new UserAccount { IsEnabled = false }.StatusText == "Disable", "停用状态文本");
});

Run("RecipeService_DuplicateName", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "hangrui-recipe-name-test-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
        var databasePath = Path.Combine(root, "hangrui.db");
        using var database = new LocalDatabase(databasePath);
        var service = new SqlSugarRecipeService(database, Path.Combine(root, "recipes.json"));

        var existingName = service.Recipes[0].Name;
        var duplicate = new BendRecipe
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = existingName,
            TotalLength = 1200,
            TubeDiameter = 25,
            BendRadius = 60
        };

        var threw = false;
        try
        {
            service.AddOrUpdate(duplicate);
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }

        AssertTrue(threw, "重复配方名称应被服务层拒绝");
    }
    finally
    {
        DeleteDirectoryWithRetry(root);
    }
});

Run("BendGeometryStrategy_UShape", () =>
{
    var total = 1200.0;
    var radius = 60.0;
    var arc = Math.PI * radius;
    var leg = (total - arc) / 2.0;
    var recipe = new BendRecipe
    {
        TotalLength = total,
        TubeDiameter = 25,
        BendRadius = radius,
        Steps = new List<BendProcessStep>
        {
            new() { StepNo = 1, SegmentLength = leg, BendAngle = 180, ToolRadius = radius },
            new() { StepNo = 2, SegmentLength = leg, BendAngle = 0, ToolRadius = radius }
        }
    };

    var calculator = new TubePathCalculator(new UShapeBendGeometryStrategy());
    AssertTrue(calculator.StrategyName == "U-Bend", "默认策略名称");
    AssertClose(total, calculator.Calculate(recipe, 1.0).TotalLength, 1e-6, "策略路径长度");
});

Run("BluetoothMockServices", () =>
{
    var mock = new MockBluetoothDeviceService();
    var devices = mock.ScanAsync().GetAwaiter().GetResult();
    AssertTrue(devices.Count == 0, "Mock扫描应返回空列表");

    var device = new BluetoothDeviceInfo { Name = "TEST", Address = "00:00:00:00:00:00" };
    var connect = mock.ConnectAsync(device).GetAwaiter().GetResult();
    var pair = mock.PairAsync(device).GetAwaiter().GetResult();
    AssertTrue(!connect.Success, "Mock连接应暂未实现");
    AssertTrue(!pair.Success, "Mock配对应暂未实现");
});

Run("ReportService_CleanOldReports", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "hangrui-report-test-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
        var service = new CsvReportService(null!, root);
        var oldFile = Path.Combine(root, "alarm-report-old.csv");
        var newFile = Path.Combine(root, "alarm-report-new.csv");
        File.WriteAllText(oldFile, "old");
        File.WriteAllText(newFile, "new");
        File.SetLastWriteTime(oldFile, DateTime.Now.AddDays(-10));
        File.SetLastWriteTime(newFile, DateTime.Now);

        var deleted = service.CleanOldReports(5);
        AssertTrue(deleted == 1, "应删除1个过期报表");
        AssertTrue(!File.Exists(oldFile), "过期报表应被删除");
        AssertTrue(File.Exists(newFile), "未过期报表应保留");
    }
    finally
    {
        DeleteDirectoryWithRetry(root);
    }
});

Run("DatabaseBackup_OncePerDay", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "hangrui-backup-test-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
        var databasePath = Path.Combine(root, "hangrui.db");
        File.WriteAllText(databasePath, "test-database");

        var service = new DatabaseBackupService();
        var first = service.BackupOncePerDay(databasePath, "startup");
        var second = service.BackupOncePerDay(databasePath, "startup");

        AssertTrue(!string.IsNullOrWhiteSpace(first), "首次应创建备份");
        AssertTrue(File.Exists(first), "备份文件应存在");
        AssertTrue(string.IsNullOrWhiteSpace(second), "同日第二次不应重复备份");
    }
    finally
    {
        Directory.Delete(root, true);
    }
});

Run("OperationLog_DefaultsToEnglish", () =>
{
    var path = Path.Combine(Path.GetTempPath(), "hangrui-ui-log-" + Guid.NewGuid().ToString("N") + ".json");
    var logPath = Path.Combine(Path.GetTempPath(), "hangrui-oplog-" + Guid.NewGuid().ToString("N") + ".log");
    try
    {
        var localization = new LocalizationService(path);
        localization.SetLanguage("zh-CN");

        var service = new FileOperationLogService(logPath);
        service.Log("Recipe", "Recipe \"Push Bending-Q235\" added to the database.");

        var entry = service.Entries[0];
        AssertTrue(entry.Level == "Info", "level 落库应为英文 Info");
        AssertTrue(entry.Category == "Recipe", "category 落库应为英文 Recipe");
        AssertTrue(entry.User == "System", "user 落库应为英文 System");
        AssertTrue(entry.Message.Contains("Push Bending-Q235", StringComparison.Ordinal), "message 参数应原样保留");

        var line = File.ReadAllText(logPath);
        AssertTrue(line.Contains("Info") && line.Contains("Recipe"), "日志文件应写入英文字段");
        AssertTrue(localization.TranslateMessage(entry.Message).Contains("配方", StringComparison.Ordinal),
            "中文界面下可按模板翻译成中文显示");
    }
    finally
    {
        if (File.Exists(path)) File.Delete(path);
        if (File.Exists(logPath)) File.Delete(logPath);
    }
});

Run("DatabaseOperationLog_DefaultsToEnglish", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "hangrui-oplogdb-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    var dbPath = Path.Combine(root, "hangrui.db");
    try
    {
        using var database = new LocalDatabase(dbPath);
        var service = new DatabaseOperationLogService(database);

        service.Log("Permission", "User 管理员 logged in.");

        var stored = database.GetLogs(10);
        AssertTrue(stored.Count == 1, "应写入一条日志");
        var entry = stored[0];
        AssertTrue(entry.Level == "Info", "数据库 level 应为英文 Info");
        AssertTrue(entry.Category == "Permission", "数据库 category 应为英文 Permission");
        AssertTrue(entry.Message == "User 管理员 logged in.", "数据库 message 应为英文模板且保留用户名");
    }
    finally
    {
        DeleteDirectoryWithRetry(root);
    }
});

Run("RecipeBendMode_StoredInEnglish", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "hangrui-bendmode-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    var dbPath = Path.Combine(root, "hangrui.db");
    var legacyPath = Path.Combine(root, "recipes.json");
    try
    {
        AssertTrue(BendModeStorage.ToStored("推弯") == "Push Bending", "历史中文推弯应映射为 Push Bending");
        AssertTrue(BendModeStorage.ToStored("拉弯") == "Pull Bending", "历史中文拉弯应映射为 Pull Bending");
        AssertTrue(BendModeStorage.FromStored("Push Bending") == "Push Bending", "英文源应原样返回");
        AssertTrue(BendModeStorage.FromStored("Pull Bending") == "Pull Bending", "英文源应原样返回");

        using var database = new LocalDatabase(dbPath);
        var legacy = new[]
        {
            new RecipeEntity
            {
                Id = "legacy-pull",
                Name = "Legacy Pull Recipe",
                BendMode = "拉弯",
                PayloadJson = "{}",
                CompensationCalculatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            }
        };
        database.SaveRecipes(legacy);
        new DatabaseMigrationService(database).Migrate();

        var stored = database.GetRecipes().Single(item => item.Id == "legacy-pull");
        AssertTrue(stored.BendMode == "Pull Bending", "迁移后历史 BendMode 应为英文 Pull Bending");

        var service = new SqlSugarRecipeService(database, legacyPath);
        var loaded = service.Recipes.Single(item => item.Id == "legacy-pull");
        AssertTrue(loaded.BendMode == "Pull Bending", "业务层读回应为英文源 Pull Bending");

        loaded.BendMode = "Push Bending";
        service.AddOrUpdate(loaded);
        var persisted = database.GetRecipes().Single(item => item.Id == "legacy-pull");
        AssertTrue(persisted.BendMode == "Push Bending", "更新后数据库 BendMode 应为英文 Push Bending");
    }
    finally
    {
        DeleteDirectoryWithRetry(root);
    }
});

Run("AlarmService_PersistsToDatabase", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "hangrui-alarmdb-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    var dbPath = Path.Combine(root, "hangrui.db");
    var legacyDir = Path.Combine(root, "alarms");
    try
    {
        using var database = new LocalDatabase(dbPath);
        var state = new FakeMachineStateService();
        var service = new AlarmService(state, legacyDir, () => "admin", database);

        state.Emit(new MachineStateSnapshot
        {
            State = MachineOperatingState.Fault,
            FaultCode = "E-STOP",
            FaultReason = "Emergency stop pressed",
            EmergencyStop = true
        });

        AssertTrue(database.GetAlarms().Count == 1, "故障报警应写入数据库 Alarms 表");
        var stored = database.GetAlarms()[0];
        AssertTrue(stored.Code == "E-STOP" && stored.Level == "Fault", "数据库应保存报警代码与级别");
        AssertTrue(stored.IsActive, "新报警应为活动状态");

        service.AcknowledgeAllActive();
        var acknowledged = database.GetAlarms()[0];
        AssertTrue(acknowledged.AcknowledgedAt.HasValue && acknowledged.AcknowledgedBy == "admin",
            "确认信息应回写数据库");

        state.Emit(new MachineStateSnapshot { State = MachineOperatingState.Running });
        var cleared = database.GetAlarms()[0];
        AssertTrue(!cleared.IsActive && cleared.ClearedAt.HasValue, "恢复状态应回写数据库");

        service.ClearHistory();
        AssertTrue(database.GetAlarms().Count == 0, "清理历史应删除数据库中的已恢复报警");
    }
    finally
    {
        DeleteDirectoryWithRetry(root);
    }
});

Run("AlarmService_MigratesLegacyJsonl", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "hangrui-alarm-migrate-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    var dbPath = Path.Combine(root, "hangrui.db");
    var legacyDir = Path.Combine(root, "alarms");
    Directory.CreateDirectory(legacyDir);
    try
    {
        var legacy = new AlarmRecord
        {
            Code = "FAULT-6",
            Level = AlarmLevel.Fault,
            Message = "Servo fault",
            Area = "Device",
            IsActive = false,
            OccurredAt = DateTime.Now.AddDays(-2),
            ClearedAt = DateTime.Now.AddDays(-2).AddMinutes(1),
            AcknowledgedAt = DateTime.Now.AddDays(-2).AddMinutes(2),
            AcknowledgedBy = "admin"
        };
        var jsonl = Path.Combine(legacyDir, $"alarms-{legacy.OccurredAt:yyyyMMdd}.jsonl");
        File.WriteAllText(jsonl, System.Text.Json.JsonSerializer.Serialize(legacy) + Environment.NewLine);

        using var database = new LocalDatabase(dbPath);
        var state = new FakeMachineStateService();
        var service = new AlarmService(state, legacyDir, () => "admin", database);

        var loaded = database.GetAlarms();
        AssertTrue(loaded.Count == 1, "旧 JSONL 归档应迁移入库");
        AssertTrue(loaded[0].Id == legacy.Id.ToString() && loaded[0].Code == "FAULT-6", "迁移应保留原记录 Id 与代码");
        AssertTrue(service.History.Count == 1 && !service.History[0].IsActive, "服务应加载迁移后的历史记录");

        var reopened = new AlarmService(state, legacyDir, () => "admin", database);
        AssertTrue(database.GetAlarms().Count == 1, "重复启动不应产生重复报警记录");

        reopened.ClearHistory();
        var afterClear = new AlarmService(state, legacyDir, () => "admin", database);
        AssertTrue(afterClear.History.Count == 0, "清理历史后重启不应从旧 JSONL 重新迁移");
    }
    finally
    {
        DeleteDirectoryWithRetry(root);
    }
});

Run("PagedViewModelBase_Pagination", () =>
{
    var vm = new TestPagedViewModel();
    AssertTrue(vm.PageSizeOptions.SequenceEqual(new[] { 10, 15, 20, 30 }), "每页条数选项应为 10/15/20/30");

    vm.SetSource(Enumerable.Range(1, 25).ToList());
    AssertTrue(vm.TotalPages == 3 && vm.FilteredCount == 25, "25 条按每页 10 条应分 3 页");
    AssertTrue(vm.Items.Count == 10 && vm.Items[0] == 1, "第一页应显示 1~10");
    AssertTrue(!vm.HasPreviousPage && vm.HasNextPage, "第一页无上一页、有下一页");

    vm.NextPageCommand.Execute();
    AssertTrue(vm.CurrentPage == 2 && vm.Items.Count == 10 && vm.Items[0] == 11, "下一页应显示 11~20");
    vm.NextPageCommand.Execute();
    AssertTrue(vm.CurrentPage == 3 && vm.Items.Count == 5 && vm.Items[0] == 21, "末页应显示 21~25");
    AssertTrue(!vm.HasNextPage, "末页无下一页");
    vm.PreviousPageCommand.Execute();
    AssertTrue(vm.CurrentPage == 2, "上一页应回到第 2 页");

    vm.SelectedPageSize = 20;
    AssertTrue(vm.CurrentPage == 1 && vm.TotalPages == 2 && vm.Items.Count == 20, "切换每页条数应回到第一页并重算页数");

    vm.PageInput = "2";
    vm.GoToPageCommand.Execute();
    AssertTrue(vm.CurrentPage == 2 && vm.Items[0] == 21, "输入合法页码应跳转到对应页");

    vm.PageInput = "0";
    vm.GoToPageCommand.Execute();
    AssertTrue(vm.CurrentPage == 1 && vm.PageInput == "1", "页码小于等于 1 应跳转到第一页");

    vm.PageInput = "-5";
    vm.GoToPageCommand.Execute();
    AssertTrue(vm.CurrentPage == 1, "负数页码应跳转到第一页");

    vm.PageInput = "99";
    vm.GoToPageCommand.Execute();
    AssertTrue(vm.CurrentPage == 2 && vm.PageInput == "2", "页码大于等于总页数应跳转到最后一页");

    vm.PageInput = "abc";
    vm.GoToPageCommand.Execute();
    AssertTrue(vm.CurrentPage == 2 && vm.PageInput == "2", "非法输入应恢复当前页码");

    vm.SetSource(new List<int>());
    AssertTrue(vm.TotalPages == 1 && vm.FilteredCount == 0 && vm.Items.Count == 0, "空数据应显示 1 页 0 条");
});

Run("LocalDatabase_QueryLogs_PagedAndFiltered", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "hangrui-logdb-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    var dbPath = Path.Combine(root, "hangrui.db");
    try
    {
        using var database = new LocalDatabase(dbPath);
        for (var index = 0; index < 520; index++)
        {
            database.AppendLog(new OperationLogEntity
            {
                Category = index % 2 == 0 ? "Recipe" : "Alarm",
                Level = index % 3 == 0 ? "Warning" : "Info",
                User = "admin",
                Message = $"Entry {index}"
            });
        }

        AssertTrue(database.CountLogs(null, null) == 520, "数据库应保留全部 520 条日志，不受 500 内存缓存限制");

        var page1 = database.QueryLogs(null, null, 1, 10);
        AssertTrue(page1.Count == 10 && page1[0].Message == "Entry 519", "第一页应为最新 10 条且倒序");

        var lastPage = database.QueryLogs(null, null, 52, 10);
        AssertTrue(lastPage.Count == 10 && lastPage[9].Message == "Entry 0", "末页应包含最早记录");

        var warnings = database.CountLogs(null, new[] { "Warning" });
        AssertTrue(warnings == 174, "按级别筛选应统计出 174 条 Warning");

        var recipeKeyword = database.QueryLogs("Entry 51", null, 1, 20);
        AssertTrue(recipeKeyword.Any(item => item.Message == "Entry 51")
                   && recipeKeyword.Any(item => item.Message == "Entry 510"), "关键字应匹配正文");
    }
    finally
    {
        DeleteDirectoryWithRetry(root);
    }
});

Run("PagedViewModelBase_QueryTipsSuccessAndFailure", () =>
{
    var tips = new RecordingTipsService();
    var vm = new TestPagedViewModel(tips);
    vm.StatusMessage = "10 items found.";

    var shouldFail = false;
    vm.SetPaged(10, (page, size) =>
    {
        if (shouldFail)
        {
            throw new InvalidOperationException("db locked");
        }

        return Enumerable.Range(1, 10).Skip((page - 1) * size).Take(size).ToList();
    });
    AssertTrue(tips.Messages.Count == 0, "构造分页数据不应弹提示");

    vm.RunQueryTip();
    AssertTrue(tips.Messages.Count == 1 && tips.Messages[0].Level == "Success"
               && tips.Messages[0].Message == "10 items found.", "查询成功应弹出成功提示");

    vm.RunPagedQuery();
    AssertTrue(tips.Messages.Count == 2 && tips.Messages[1].Level == "Success"
               && tips.Messages[1].Message == "Page 1 of 1 (10 records)", "翻页/跳转应弹出分页提示而非上次的 StatusMessage");

    shouldFail = true;
    vm.RunPagedQuery();
    AssertTrue(tips.Messages.Count == 3 && tips.Messages[2].Level == "Error"
               && tips.Messages[2].Message == "Query failed: db locked", "查询失败应弹出失败提示");
    AssertTrue(vm.StatusMessage == "Query failed: db locked", "查询失败应更新状态文案");
});

Run("AlarmService_ChangedOnlyWhenAlarmDataChanges", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "hangrui-alarmchanged-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    var legacyDir = Path.Combine(root, "alarms");
    try
    {
        var state = new FakeMachineStateService();
        var service = new AlarmService(state, legacyDir);
        var changedCount = 0;
        service.Changed += (_, _) => changedCount++;

        state.Emit(new MachineStateSnapshot { State = MachineOperatingState.Idle });
        state.Emit(new MachineStateSnapshot { State = MachineOperatingState.Ready });
        state.Emit(new MachineStateSnapshot { State = MachineOperatingState.Running });
        AssertTrue(changedCount == 0, "无报警数据变化的状态轮询不应触发 Changed");

        state.Emit(new MachineStateSnapshot
        {
            State = MachineOperatingState.Fault,
            FaultCode = "E-STOP",
            EmergencyStop = true
        });
        AssertTrue(changedCount == 1, "新增故障报警应触发一次 Changed");

        state.Emit(new MachineStateSnapshot { State = MachineOperatingState.Fault, FaultCode = "E-STOP" });
        AssertTrue(changedCount == 1, "持续故障但报警未变化时不应重复触发 Changed");

        state.Emit(new MachineStateSnapshot { State = MachineOperatingState.Running });
        AssertTrue(changedCount == 2, "恢复活动报警应触发一次 Changed");

        service.AcknowledgeAllActive();
        AssertTrue(changedCount == 2, "无未确认报警时确认全部不应触发 Changed");
    }
    finally
    {
        DeleteDirectoryWithRetry(root);
    }
});

Run("UserEditViewModel_RejectsDuplicateLoginName", () =>
{
    var existing = new[] { "admin", "engineer", "operator" };

    var newVm = new UserEditViewModel(null, true, existing)
    {
        UserName = "ADMIN",
        DisplayName = "Another Admin",
        Password = "secret123"
    };
    AssertTrue(!newVm.Validate(), "新增时登录名重复（忽略大小写）应校验失败");
    AssertTrue(newVm.StatusMessage.Contains("already exists"), "应给出登录名已存在的明确提示");

    newVm.UserName = "admin2";
    AssertTrue(newVm.Validate(), "新增时唯一的登录名应通过校验");

    var editVm = new UserEditViewModel(
        new UserAccount { UserName = "engineer", DisplayName = "Engineer", Role = UserRole.Engineer },
        false,
        existing)
    {
        Password = string.Empty
    };
    AssertTrue(editVm.Validate(), "编辑时保持原登录名不应判重复");

    editVm.UserName = "operator";
    AssertTrue(!editVm.Validate(), "编辑时改为他人登录名应校验失败");
});

Console.WriteLine(failures == 0 ? "ALL_TESTS_PASSED" : $"TESTS_FAILED={failures}");
return failures == 0 ? 0 : 1;

void Run(string name, Action test)
{
    try
    {
        test();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception ex)
    {
        failures++;
        Console.WriteLine($"FAIL {name}: {ex.Message}");
    }
}

void AssertTrue(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

void AssertClose(double expected, double actual, double tolerance, string message)
{
    if (Math.Abs(expected - actual) > tolerance)
    {
        throw new InvalidOperationException($"{message}: expected={expected}, actual={actual}");
    }
}

void DeleteDirectoryWithRetry(string path)
{
    for (var index = 0; index < 10; index++)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, true);
            }

            return;
        }
        catch (IOException)
        {
            Thread.Sleep(100);
        }
    }
}

sealed class TestPagedViewModel : PagedViewModelBase
{
    public TestPagedViewModel(ITipsService? tipsService = null) : base(tipsService) { }

    public ObservableCollection<int> Items { get; } = new();

    public string StatusMessage { get; set; } = string.Empty;

    protected override string? QueryTipMessage => StatusMessage;

    protected override void SetQueryErrorStatus(string message) => StatusMessage = message;

    public void SetSource(IReadOnlyList<int> source) => SetPageSource(source, Items);

    public void SetPaged(int total, Func<int, int, IReadOnlyList<int>> loader)
        => SetPagedQuery(total, loader, Items);

    public void RunPagedQuery() => ExecutePagedQuery();

    public void RunQueryTip() => ShowQueryTip();
}

sealed class RecordingTipsService : ITipsService
{
    public List<(string Level, string Message)> Messages { get; } = new();

    public void ShowSuccess(string message) => Messages.Add(("Success", message));
    public void ShowInfo(string message) => Messages.Add(("Info", message));
    public void ShowWarning(string message) => Messages.Add(("Warning", message));
    public void ShowError(string message) => Messages.Add(("Error", message));
}

sealed class FakeMachineStateService : IMachineStateService
{
    public MachineStateSnapshot Current { get; private set; } = new();

    public event EventHandler<MachineStateSnapshot>? StateChanged;

    public void Emit(MachineStateSnapshot snapshot)
    {
        Current = snapshot;
        StateChanged?.Invoke(this, snapshot);
    }

    public void SetConnected(string message = "PLC connected; waiting for acquisition data.") { }

    public void SetDisconnected(string message = "Please check the PLC connection or communication settings.") { }

    public void UpdateFromTags(IReadOnlyList<PlcTagReadResult> readings) { }
}
