using System.IO;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Infrastructure;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Localization;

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
    var arcEnd = points.Last(point => point.Label == "弯弧 1");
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
    var jsonPath = Path.Combine(AppContext.BaseDirectory, "en-US.json");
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
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Operator, ViewNames.UserManagement) == false, "操作员不能访问用户管理");
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Operator, ViewNames.SystemSettings) == false, "操作员不能访问系统设置");
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Engineer, ViewNames.RecipeManagement), "工程师可以访问配方管理");
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Engineer, ViewNames.UserManagement) == false, "工程师不能访问用户管理");
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Administrator, ViewNames.UserManagement), "管理员可以访问用户管理");
    AssertTrue(PermissionPolicy.CanAccessView(null, ViewNames.UserManagement) == false, "未登录不能访问受限页面");
    AssertTrue(PermissionPolicy.CanSeeNavigationItem(null, ViewNames.UserManagement), "未登录仍显示导航项");
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Operator, ViewNames.LogManagement) == false, "操作员不能访问日志管理");
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Engineer, ViewNames.LogManagement), "工程师可以访问日志管理");
    AssertTrue(PermissionPolicy.CanAccessView(UserRole.Administrator, ViewNames.LogManagement), "管理员可以访问日志管理");
    AssertTrue(PermissionPolicy.CanViewLogs(UserRole.Engineer) && PermissionPolicy.CanViewLogs(UserRole.Administrator), "日志查看权限");
    AssertTrue(PermissionPolicy.CanViewLogs(UserRole.Operator) == false, "操作员无日志查看权限");
});

Run("UserAccount_RoleTextAndStatusText", () =>
{
    AssertTrue(new UserAccount { Role = UserRole.Administrator }.RoleText == "管理员", "管理员显示文本");
    AssertTrue(new UserAccount { Role = UserRole.Engineer }.RoleText == "工程师", "工程师显示文本");
    AssertTrue(new UserAccount { Role = UserRole.Operator }.RoleText == "操作员", "操作员显示文本");
    AssertTrue(new UserAccount { IsEnabled = true }.StatusText == "启用", "启用状态文本");
    AssertTrue(new UserAccount { IsEnabled = false }.StatusText == "停用", "停用状态文本");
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
    AssertTrue(calculator.StrategyName == "U型弯", "默认策略名称");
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

Run("HistoryService_JsonlAppendAndLegacyRead", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "hangrui-history-test-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
        var service = new JsonHistoryService(root);
        var timestamp = DateTime.Today.AddHours(1);
        service.Append(new[]
        {
            new HistoryDataPoint { Timestamp = timestamp, TagName = "目标弯曲角度", Group = "折弯", Value = 90, Unit = "°" },
            new HistoryDataPoint { Timestamp = timestamp.AddMinutes(1), TagName = "系统压力", Group = "液压", Value = 12.5, Unit = "MPa" }
        });

        var jsonl = Path.Combine(root, $"history-{timestamp:yyyyMMdd}.jsonl");
        AssertTrue(File.Exists(jsonl), "应生成JSONL历史文件");
        AssertTrue(service.QueryAll(timestamp, timestamp.AddMinutes(2), 100).Count == 2, "应读取JSONL数据");

        var legacy = Path.Combine(root, $"history-{timestamp:yyyyMMdd}.json");
        var legacyJson = System.Text.Json.JsonSerializer.Serialize(new[]
        {
            new HistoryDataPoint { Timestamp = timestamp.AddMinutes(2), TagName = "滑块位置", Group = "折弯", Value = 10, Unit = "mm" }
        });
        File.WriteAllText(legacy, legacyJson);

        AssertTrue(service.QueryAll(timestamp, timestamp.AddMinutes(3), 100).Count == 3, "应兼容读取旧JSON数据");
    }
    finally
    {
        DeleteDirectoryWithRetry(root);
    }
});

Run("ReportService_CleanOldReports", () =>
{
    var root = Path.Combine(Path.GetTempPath(), "hangrui-report-test-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
        var service = new CsvReportService(null!, null!, root);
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
