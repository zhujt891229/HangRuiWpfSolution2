# 航锐折弯机上位机（HangRuiBendApp）

> 项目目标：替代原 WinCC，建设金属圆管折弯机的全功能上位机，覆盖 PLC 通信、设备监控、报警归档、报表、用户权限、3D 折弯演示与现场联调能力。
>
> 当前技术栈：WPF（.NET 10）+ Prism 9（DryIoc）+ S7.Net Plus + HelixToolkit.WPF + SqlSugarCore + SQLite。
>
> 文档更新时间：2026-12-22
>
> **文档维护约定：每次新增/修改功能、页面、配置、数据文件或依赖后，必须同步更新本文件，并视情况更新 `docs/` 下的相关文档。**

---

## 1. 项目概览

| 项目 | 说明 |
|---|---|
| 解决方案 | `HangRuiWpfSolution2.slnx` |
| 主程序 | `HangRuiBendApp`（WPF，`net10.0-windows`） |
| PLC 类型 | 西门子 S7 系列，默认 S7-1500，ISO-TCP 102 端口 |
| 通信库 | `S7netplus` 0.20.0 |
| UI 框架 | Prism 9.0.537（模块化、区域导航、MVVM、事件总线） |
| 3D 可视化 | HelixToolkit.Wpf 2.27.3 |
| 数据存储 | SQLite 为主（用户、配方、操作日志、报警历史、数据库版本）；点位库、限位、旧数据迁移仍使用 JSON |
| 报表格式 | CSV（UTF-8 带 BOM，Excel 可直接打开） |

### 当前已实现能力

- PLC 连接、断开、自动重连、周期采集、批量/分组读取与参数热更新
- 点位资产库：全部点位 1309 点、29 个分组，当前运行加载 30 个折弯相关点位
- 设备总览、零件参数（导航项 `Recipe Settings`，页面标题「零件参数管理 / Part Parameter Management」）、3D 折弯演示、手动控制
- 报警中心（合并原报警列表/报警统计）：实时与历史页签（活动摘要、筛选、确认审计、清理历史）+ 统计分析页签（时段 KPI、MTTR/MTBF、按代码/区域频次分布）
- 整机工序状态模型：按 PLC 反馈推断上料至下料的当前阶段，记录节拍、完成数量与阶段历史
- 报表中心（报警报表、工序阶段报表 CSV 导出、打开目录与过期清理）
- 用户管理：新增、修改、启用/停用、删除、角色分配、密码维护与操作审计，并保护当前用户和最后一个管理员
- 配方推弯补偿：新建配方时按实测 `D1/D2/L/R` 计算角度补偿与额外推折长度，并随配方持久化，修改关键参数后自动失效重算
- 系统设置（PLC 参数、存储统计与清理、离线模拟、界面语言、最小字体大小）
- 日志管理（操作日志查询、按级别/关键字筛选；管理员和工程师可查看）
- 离线模拟数据源（正常运行/急停/系统故障/恢复正常）
- 主窗口实时报警弹窗提醒（故障级手动处理、警告/提示级自动关闭）
- 通信诊断（含点位诊断、轴状态、分系统监控三个页签）
- 全局中英文界面切换（源码与存储基准为英文，仅在中文界面按需把静态页面、动态状态、报警弹窗、下拉选项与点位名称译为中文）
- 全局异常捕获与崩溃日志

---

## 2. 解决方案结构

```
HangRuiWpfSolution2/
├─ HangRuiBendApp/                     # 启动程序、主窗口、全局服务注册
├─ HangRuiBendApp.Communication/       # PLC 通信、点位资产库读取、连接参数
├─ HangRuiBendApp.Core/                # 设备状态、报警、历史、报表、配方、仿真、路径算法
├─ HangRuiBendApp.Infrastructure/      # 认证权限、操作日志、事件、用户/管件模型、Mock 服务
├─ HangRuiBendApp.Localization/        # 中英文切换、翻译词典、静态资源字典与全局动态文本翻译管理器
├─ HangRuiBendApp.Modules.Bending/     # 业务页面与 ViewModel（Prism 模块）
├─ HangRuiBendApp.Visualization/       # 3D 折弯场景与动画
├─ tools/Import-TagLibrary.ps1         # 点位资产库导入工具脚本
├─ tools/LocalizationInverter/         # 词典反转与中→英批量替换工具（invert/analyze/replace/json）
└─ docs/                               # 规划、架构、需求假设、联调检查等文档
```

### 2.1 项目依赖关系

| 项目 | 目标框架 | 主要依赖 | 引用项目 |
|---|---|---|---|
| `HangRuiBendApp` | `net10.0-windows`（WPF） | Prism.DryIoc 9.0.537、S7netplus 0.20.0 | Communication / Core / Infrastructure / Localization / Modules.Bending |
| `HangRuiBendApp.Modules.Bending` | `net10.0-windows`（WPF） | Prism.Wpf 9.0.537 | Communication / Core / Infrastructure / Localization / Visualization |
| `HangRuiBendApp.Localization` | `net10.0-windows`（WPF） | — | — |
| `HangRuiBendApp.Visualization` | `net10.0-windows`（WPF） | HelixToolkit.Wpf 2.27.3、Prism.Wpf 9.0.537 | Core |
| `HangRuiBendApp.Core` | `net10.0` | — | Communication / Infrastructure |
| `HangRuiBendApp.Communication` | `net10.0` | S7netplus 0.20.0 | — |
| `HangRuiBendApp.Infrastructure` | `net10.0` | Prism.Core 9.0.537、SqlSugarCore 5.1.4.222、Microsoft.Data.Sqlite 11.0.1 | — |

调用方向：App → Modules.Bending / Visualization / Core / Communication / Infrastructure；业务模块不反向依赖 App。

---

## 3. 分层与核心模块

### 3.1 `HangRuiBendApp.Communication`

| 组件 | 职责 |
|---|---|
| `IPlcService` / `PlcService` | 连接 PLC、读写点位、批量读取、多分组读取、周期采集、自动重连、连接参数热更新 |
| `ITagCatalogService` / `JsonTagCatalogService` | 读取运行点位 `plctags.json` |
| `ITagLibraryService` / `JsonTagLibraryService` | 读取 `taglibrary/` 资产库与保存 `connections.json` |
| `PlcConnectionSettings` | IP、端口、CPU 型号、机架/槽位、轮询周期、超时、重连退避、原始连接名、备注 |
| `PlcTagReadResult` | 点位读取结果（原始值、工程值、单位、时间、变化标志） |
| `TagDescriptor` / `TagGroupInfo` | 点位描述与分组信息 |

通信行为：

- 默认连接参数来自 `taglibrary/connections.json`
- 连接失败或断线后按 `ReconnectBaseDelayMs` 指数退避到 `ReconnectMaxDelayMs`
- 手动 `Disconnect()` 后不自动重连
- `ApplyConnectionSettingsAsync()` 支持运行时修改 IP/端口/CPU/机架/槽位/轮询周期等并重建通信对象，必要时自动重连
- `ReadGroupsAsync()` 支持分系统监控一次性读取多个点位组

### 3.2 `HangRuiBendApp.Core`

| 组件 | 职责 |
|---|---|
| `MachineStateService` | 根据点位读数判定设备状态（运行/待机/就绪/故障/断开），校验压力、行程、角度限位 |
| `AlarmService` | 活动报警、历史报警、SQLite 持久化、确认审计、旧 JSONL 迁移；仅在报警数据实际变化时触发 `Changed`（避免 PLC 轮询导致界面高频无效刷新） |
| `CsvReportService` | 导出报警与工序阶段耗时 CSV 报表 |
| `SimulationService` | 离线模拟数据源，驱动设备状态与报警 |
| `ProductionFlowService` / `IProductionFlowService` | 根据 PLC 反馈推断整机工序阶段，记录生产节拍、完成数量与阶段历史 |
| `JsonRecipeService` / `IRecipeService` | 配方 JSON 加载与保存（含推弯补偿输入与结果） |
| `BendCompensationService` / `IBendCompensationService` | 按 Δθ = atan((D2−D1)/L)、ΔL = R×Δθ 计算推弯角度补偿与额外推折长度 |
| `TubePathCalculator` / `ITubePathCalculator` | 路径解算外观，委托给当前几何策略 |
| `IBendGeometryStrategy` / `UShapeBendGeometryStrategy` | 可替换的折弯几何策略；当前实现为等长双工步 U 型弯 |
| `JsonLimitSettingsService` | 限位参数读取与保存 |
| `FaultReasonMapper` | 故障代码到英文故障原因的映射 |

### 3.3 `HangRuiBendApp.Infrastructure`

| 组件 | 职责 |
|---|---|
| `AuthService` / `IAuthService` | 登录认证、角色权限、用户新增/修改/启用停用/删除、`users.json` 持久化、账号保护规则 |
| `FileOperationLogService` | 操作审计日志写入 `logs/operation.log` 并维护内存最近记录 |
| `ITipsService` | 轻量提示服务接口；成功操作弹出自动消失的非阻塞 Tips（类似 SunnyUI ShowTips），WPF 实现见 `HangRuiBendApp/Services/TipsService.cs` |
| `MockDeviceStatusService` | 顶部设备状态栏事件发布 |
| `MockMachineService` / `MockTubeProgramService` | 无设备时的基础模拟服务 |
| `UserAccount` / `UserRole` / `Permission` | 用户账户、角色与权限模型 |
| `ViewNames` / `RegionNames` | 视图名称与 Prism 区域名称常量 |
| `DeviceStatusChangedEvent` / `MachineStatusChangedEvent` | Prism 事件总线事件 |

### 3.4 `HangRuiBendApp.Modules.Bending`

业务页面集中在此 Prism 模块中，通过 `BendingModule.RegisterTypes()` 注册导航视图。

页面与功能：

| 导航名称 | 视图 | ViewModel | 说明 |
|---|---|---|---|
| 运行总览 | `MachineDashboardView` | `MachineDashboardViewModel` | 设备状态、关键参数概览 |
| 生产流程 | `ProductionFlowView` | `ProductionFlowViewModel` | 上料至下料工序状态、节拍、激活信号、阶段历史与阶段耗时报表导出 |
| 零件参数 | `RecipeManagementView` | `RecipeManagementViewModel` | 导航项 `Recipe Settings`；页面标题「零件参数管理 / Part Parameter Management」；按关键字和弯曲模式查询配方列表；弹窗新增/编辑；删除确认；数据库分字段存储 |
| 3D 视图 | `BendSimulationView` | `BendSimulationViewModel` | 折弯流程动画与 3D 展示 |
| 手动控制 | `ManualControlView` | `ManualControlViewModel` | 点动、夹紧、回零、停止等手动指令 |

| 报警中心 | `AlarmCenterView` | `AlarmCenterViewModel` | 入口为左上角状态框（顶部导航无单列按钮）；「实时与历史」「统计分析」页签：活动摘要、关键字/级别筛选（级别含 `All`/`Info`/`Warning`/`Fault`，默认 `All`）、确认、审计列、清理已恢复历史（二次确认，删除数据库记录并保留活动报警）、时段 KPI、MTTR/MTBF、代码/区域分布 |
| 报表中心 | `ReportCenterView` | `ReportCenterViewModel` | 报警/工序阶段报表导出、打开目录、过期报表清理 |

| 通信诊断 | `CommunicationDiagnosticsView` | `CommunicationDiagnosticsViewModel` | 连接/断开、开始/停止采集、点位实时值；以「点位诊断 / 轴状态 / 分系统监控」三个页签整合原轴状态与分系统监控页面，切换页签时由单一 ViewModel 统一切换 PLC 订阅分组（避免多页面争抢订阅组），分系统监控支持按上料/弯曲/测量/平台切换与手动刷新 |
| 系统设置 | `SystemSettingsView` | `SystemSettingsViewModel` | 页面顶部无单独大标题，直接以放大的「系统设置 / 用户管理」页签（字号 22、SemiBold、内边距 20,12）作为主标识；以这两个页签整合原用户管理页面；系统设置含语言与字体大小（同行并排）、PLC 参数、限位、存储管理、离线模拟；用户管理页签按条件查询用户、弹窗新增/编辑（含“账户状态 → 启用”选项）、删除确认、账户与角色维护，使用独立的 `UserStatusMessage` 与系统设置状态隔离 |
| 日志管理 | `LogManagementView` | `LogManagementViewModel` | 操作日志直接按条件分页查询数据库（最多 5000 条）、按级别/关键字筛选（管理员和工程师可查看） |

其他窗口/控件：

- `LoginWindow`：登录对话框；输入账号和密码后按 Enter 可直接提交登录
- `MoldRadiusDialog`：弯模半径录入
- `AngleCorrectionWindow`：角度修正；U 型示意图含 D1、D2 水平双向箭头与 L 竖直双向箭头，用于对照测量输入
- `RemoteControlView`：左侧导航区域；遥控器按钮使用蓝牙图标贴图，点击后打开蓝牙设备弹窗
- `BluetoothDeviceWindow`：蓝牙设备弹窗，依赖 `IBluetoothDeviceScanner` / `IBluetoothConnector` / `IBluetoothPairingService` 接口；当前使用 Mock 占位，真实蓝牙功能待设备型号确认后接入
- `BendingNavigationView`：顶部页面导航

### 3.5 `HangRuiBendApp.Visualization`

- `BendSimulationView` / `BendSimulationViewModel`
- 基于 HelixToolkit 的三维折弯场景
- 根据 `TubePathCalculator` 输出生成圆管中心线点集
- 同步推弯模具、送料滚轮、接料台与折弯进度

### 3.6 `HangRuiBendApp`（启动项目）

- `App.xaml.cs`：注册所有服务与模块、初始化本地化管理器、创建主窗口、未登录按钮拦截、全局异常处理
- `MainWindow.xaml` / `MainWindowViewModel`：顶部设备状态条（宽度按 `28*:72*` 占顶部内容区 28%）、登录/注销、模式选择、总数量、实时报警弹窗、导航区域承载；顶部参数条按 `Auto / * / Auto` 三列布局，窄窗口下优先保证“开始生产”“F5停止”完整显示，中间登录/注销/当前用户区裁切溢出；左上角状态框已合并为报警中心入口（可点击按钮，手型光标、悬停加粗边框、右侧 `›` 箭头与中英本地化 ToolTip「点击查看报警中心」），点击时校验登录（未登录弹登录提示）与权限后携 `functionKey=ViewNames.AlarmCenter` 导航，顶部导航不再单列「报警中心」按钮
- `Services/LoginDialogService.cs`、`MoldRadiusDialogService.cs`：对话框服务

### 3.7 `HangRuiBendApp.Localization`

| 组件 | 职责 |
|---|---|
| `ILocalizationService` / `LocalizationService` | 管理当前语言、加载内嵌英译中词典与动态模板、持久化 `ui-settings.json`、同步区域文化 |
| `LocalizationManager` | 全局 WPF 文本翻译管理器：跟踪控件文本属性、捕获动态绑定文本、处理窗口与下拉弹出层并支持实时切换 |
| `LanguageOption` | 语言选项（`en-US` English、`zh-CN` 中文） |
| `Translations/zh-CN.json` | 英译中精确词典、动态文本模板与技术词汇表（由 `tools/LocalizationInverter` 依据 `en-US.json` 反转生成） |

翻译策略（**英文源 + 英译中**）：

- 源码、数据库默认值、CSV、报警/历史/点位库与日志均以英文为唯一源文本；英文界面直接显示，不做翻译
- 仅当用户在系统设置中切换为 `中文` 时，`LocalizationService` 才按 `zh-CN.json` 把英文源译为中文
- 精确词典优先，覆盖静态页面文字、状态消息、报警/角色/点位/分组名称等
- 动态文本模板支持带变量的状态、日志、连接、报警与提示消息，且保留参数原值
- 技术词汇表对未逐条收录的点位名称做兜底翻译，并按英文单词边界匹配，避免误嵌入 `Setup`/`Startup` 等单词内部
- 静态界面文本采用资源字典 + `DynamicResource` 方案，语言切换时替换 `Strings.en-US.xaml`（英文源） / `Strings.zh-CN.xaml`（中文翻译）
- 动态状态消息、报警弹窗、模板文本继续使用 `LocalizationManager` 实时翻译
- 切换语言时无需重启，当前已加载界面、动态文本与下拉弹出层立即刷新
- 语言设置保存在运行目录 `ui-settings.json`，下次启动自动恢复

### 4.4 全局控件样式规范

在 `App.xaml` 中以隐式样式统一各页面控件外观，页面局部操作按钮样式通过 `BasedOn="{StaticResource {x:Type Button}}"` 继承并保持各自背景色（蓝/红/灰）：

- **Button**：`MinWidth=76`、`Width=Auto`（随文字自动伸缩）、`Height=30`、`Padding=10,4`、`FontSize=15`、`Cursor=Hand`；导航栏 `NavButtonStyle` 为独立样式（含 `24×24` 图标，`Padding=10,7`、`FontSize14`、高度由内容撑开），遥控器正方形图标按键与轴点动小按钮同样保留其专用几何尺寸
- **ComboBox**：`Height=30`
- **DatePicker**：`Height=30`、`FontSize=FontSize14`、`VerticalContentAlignment=Center`，使用独立模板与 `DatePickerCalendarButtonStyle`（下拉箭头按钮 `22×24`），隔离全局 `Button` 样式以免撑宽日历按钮、挤压日期文本；报表中心起止日期框宽度 `150`，与同级 `ComboBox`、保留天数输入框（`Height=30`）对齐
- **DataGrid**：`GridLinesVisibility=All`、`HeadersVisibility=Column`、`RowHeight=30`、`FontSize=FontSize14`，所有页面统一，列头高度、列头字体与内容字体与报警中心保持一致；选中单元格背景为浅蓝色 `#BFDBFE`（失焦时不变浅灰），聚焦时叠加蓝色边框 `#2563EB`

#### 查询分页

报警中心（实时与历史）、日志管理、配方管理三个页面共用 `PagedViewModelBase` 实现分页查询：每页条数可通过下拉框选择 `10 / 15 / 20 / 30`（默认 10），支持上一页/下一页翻页、输入页码点击「跳转」、显示「当前页 / 总页数（筛选条数）」；跳转页码小于等于 1 时到第一页，大于等于总页数时到最后一页，非法输入不跳转；查询条件变化或切换每页条数时自动回到第一页。其中报警中心与配方管理使用内存分页，日志管理通过 `ILocalDatabase.CountLogs` / `QueryLogs` 直接分页查询 SQLite，可查到数据库内全部日志（最多 5000 条，不受 500 条内存缓存限制）。分页按钮（刷新、跳转、上一页、下一页）均提供中英本地化 ToolTip 提示；查询/刷新成功后通过 `ITipsService.ShowSuccess` 弹出本地化后的查询条数摘要；翻页/跳转/切换每页条数成功后弹分页提示（如「第 1 / 1 页（共 1 条记录）」），与上一次业务操作的 `StatusMessage` 解耦；失败时通过 `ITipsService.ShowError` 弹出失败提示并更新状态文案。

---

## 4. 关键业务流程

### 4.1 程序启动

```
App.OnStartup
→ RegisterTypes 注册通信/认证/报警/报表/模拟服务
→ ConfigureModuleCatalog 加载 BendingModule
→ CreateShell 创建 MainWindow 并注入 MainWindowViewModel
→ 实例化 IAlarmService
→ BendingModule.OnInitialized 注册导航区域并默认打开“运行总览”
```

### 4.2 PLC → 状态 → 报警

```
PlcService 周期采集
→ TagsUpdated
→ MachineStateService.UpdateFromTags
  ├─ 急停/系统故障/限位越限 → Fault
  ├─ 循环使能 → Running
  ├─ 伺服使能 → Ready
  └─ 其他 → Idle
→ AlarmService 监听 StateChanged，产生/恢复活动报警并归档
→ MainWindowViewModel 弹窗提醒新报警
→ 各页面刷新
```

### 4.3 报警处理与统计

- 报警级别：`Info` / `Warning` / `Fault`
- 报警历史写入 SQLite `Alarms` 表；首次启动时把旧 `logs/alarms/alarms-*.json*` 归档迁移入库
- `Acknowledge` 记录确认时间与确认人，回写数据库并写入操作日志
- 新报警弹窗：
  - 故障级保持显示，需手动确认或关闭
  - 非故障级 10 秒自动关闭
- 启动时会把历史文件中的残留活动报警纳入初始化列表，但不会对历史残留弹窗
- 设备从断开/故障进入正常状态时，残留活动报警自动标记恢复
- 报警中心「统计分析」页签基于历史归档计算 MTTR（已恢复报警平均恢复时长）与 MTBF 近似值（相邻故障级报警平均间隔）

### 4.4 离线模拟

`SimulationService` 在无 PLC 连接时每秒生成模拟点位：

| 场景 | 行为 |
|---|---|
| 正常运行 | 生成正常工艺数据，满足限位条件，不触发报警 |
| 急停报警 | 触发 `E-STOP` 故障报警 |
| 系统故障 | 触发故障代码 `6`（伺服故障）报警 |
| 恢复正常 | 恢复正常状态，活动报警恢复 |

- 模拟数据同时写入设备状态与历史服务
- PLC 已连接时拒绝启动/自动停止模拟
- 系统设置页提供场景选择与启停控制

### 4.5 用户与权限

- 用户数据保存在本地 SQLite 数据库 `data/hangrui.db`；首次运行自动从旧 `users.json` 迁移
- 未登录时点击“登录”按钮直接打开登录窗口；点击主界面其他按钮会先弹出登录提示再打开登录窗口；登录弹窗内部的“登录/取消”按钮不参与拦截；登录成功后顶部“登录”按钮自动置灰不可用，注销后恢复可用，并按角色刷新导航
- 操作员：隐藏“系统设置”“零件参数”“日志管理”
- 工程师：隐藏“系统设置”，保留“零件参数”“日志管理”
- 管理员：显示全部导航菜单
- 首次启动自动生成默认账户：`operator` / `engineer` / `admin`，默认密码 `123456`
- 角色：操作员、工程师、管理员
- 权限由 `PermissionPolicy` 集中判断，页面访问、导航可见性和按钮权限使用同一规则
- 权限通过 `Permission` 控制，例如：
  - `AlarmAcknowledge`：报警确认
  - `SystemSettings`：系统设置
  - `ManageUsers`：用户管理
  - 历史/报表/写点位等权限
- 系统设置的「用户管理」页签支持按登录名/显示名称/中文角色/英文角色枚举/账户状态查询，弹窗新增、弹窗编辑（含“启用”选项）和删除确认；新增/改名弹窗校验阶段即按现有登录名查重（忽略大小写），重复时提示「登录名已存在，请更换后再保存。」并阻止提交
- 新增用户必须填写密码；编辑用户时密码留空表示保持原密码
- 用户密码使用 PBKDF2 加盐哈希保存，数据库不保存明文密码；旧明文密码在首次启动/登录时自动迁移
- 数据库结构版本记录在 `SchemaVersion` 表，迁移前依赖启动备份机制
- 禁止删除当前登录用户和最后一个管理员
- 禁止停用当前登录用户、禁用最后一个管理员或将最后一个管理员降级
- 禁用账号不能登录
- 所有用户变更写入本地数据库，并记录到操作日志表

### 4.6 配方管理与推弯补偿流程

主页“弯曲模式”选择“拉弯”时，会弹出“请输入模具半径”对话框；选择“推弯”时，主页模具半径显示为 `0 mm`。

配方管理页面仿照用户管理页面：

- 顶部输入查询条件，可按配方名称、材质、弯曲模式过滤
- 提供“查询、新增、编辑、删除”按钮
- 配方列表直接显示管件参数和几何计算结果
- 右侧不再显示配方操作内容

新增/编辑配方通过弹窗完成：

1. 输入弯曲模式、材质、总长、管件直径、壁厚、折弯半径。
2. 配方名称自动按“弯曲模式-材质-总长-折弯半径”生成，允许修改。
3. 腿长与弯曲弧长同步计算：
   - 弯曲弧长：`π × 折弯半径`
   - 单侧腿长：`(总长 - 弯曲弧长) / 2`
4. 弯曲模式为推弯时，弹窗显示推弯补偿区域：
   - 录入测量间距 `L`、实测跨度 `D1`、`D2`
   - 点击“计算补偿”
   - 公式：`Δθ = atan((D2 - D1) / L)`，`ΔL = R × Δθ`
5. 弯曲模式为拉弯时，隐藏推弯补偿区域。
6. 点击“保存”后写入 SQLite 数据库 `Recipes` 表。

数据库层通过 `IX_Recipes_Name` 唯一索引保证配方名称唯一，服务层在保存前也会再次校验；推弯补偿以 `PushBendingCompensation` 为正式字段，旧字段 `PushStrokeCompensation` 仅用于兼容历史数据。
`BendMode` 列固定存储英文（`Push Bending` / `Pull Bending`），业务层同样以英文为源；`BendModeStorage` 仅用于把历史中文值规范化为英文，数据库迁移 v4 会把历史中文值转换为英文，界面与筛选、补偿计算等业务逻辑不受影响。

配方参数在数据库中分字段存储：

```text
Id / Name / BendMode / Material / TotalLength / TubeDiameter / WallThickness
BendRadius / LegLength / BendArcLength
CompensationMeasurementSpan / CompensationD1 / CompensationD2
CompensationAngleDegrees / PushStrokeCompensation / PushBendingCompensation / IsCompensationCalculated
CompensationCalculatedAt / PayloadJson / UpdatedAt
```

其中 `PayloadJson` 仅保留工步等复杂内容；旧数据库和旧 `recipes.json` 会在首次运行时兼容迁移。

### 4.7 界面语言切换

- **默认主语言为 `English`（面向以英语为主的用户群体）**；首次启动或 `ui-settings.json` 不存在时即英文界面
- “系统设置 → 语言 → 界面语言”支持选择 `English` 或 `中文`，手动切换并持久化后可覆盖默认语言
- 切换后立即生效：
  - 主窗口标题、状态条与顶部导航
  - 当前页面及后续打开的所有页面
  - 动态状态消息、报警弹窗、操作日志、表格/按钮/下拉选项
- 语言选择持久化到运行目录 `ui-settings.json`，重启后保持
- 英文模式下同步将区域文化切换为 `en-US`，日期控件等系统文本同步显示英文
- **操作日志全英文落库**：源码与存储基准均为英文，`level` / `category` / `message` 三字段直接写入 SQLite 与日志文件（默认 `Info` / `System`），不受当前界面语言影响；中文界面下按模板翻译成中文显示，日志管理页按级别筛选同时兼容英文新日志与历史中文日志

### 4.8 数据与日志文件

| 文件/目录 | 位置（相对运行目录） | 说明 |
|---|---|---|
| 运行点位 | `plctags.json` | 30 个折弯相关点位与默认连接参数 |
| 全部点位库 | `taglibrary/tags.all.json` | 1309 个点位 |
| 点位分组 | `taglibrary/groups.json` | 29 个分组 |
| 连接参数 | `taglibrary/connections.json` | PLC 连接配置，可在系统设置保存 |
| 限位参数 | `limits.json` | 压力/Y1/X 位置/角度/角度偏差限位，可在系统设置“限位设置”中查看与修改，保存后立即生效 |
| 本地数据库 | `data/hangrui.db` | SQLite 数据库，保存用户、配方、操作日志、报警历史（Alarms 表）与结构版本 |
| 数据库备份 | `data/backups/*.db.bak` | 启动每日备份与后续结构升级前备份 |
| 数据库版本 | `SchemaVersion` 表 | 记录当前数据库结构版本，当前版本为 4 |
| 配方旧文件 | `recipes.json` | 旧版配方迁移来源；程序优先读取数据库 |
| 用户旧文件 | `users.json` | 旧版用户迁移来源；程序优先读取数据库 |
| 界面语言设置 | `ui-settings.json` | 当前语言（`zh-CN` / `en-US`） |
| 操作日志旧文件 | `logs/operation.log` | 旧版日志迁移来源；新日志写入数据库 |
| 报警归档旧文件 | `logs/alarms/alarms-yyyyMMdd.jsonl` | 旧版按天分片归档，仅首次启动时迁移入库；新报警写入数据库 Alarms 表 |
| 崩溃日志 | `logs/crash.log` | 未处理异常 |
| 报表输出 | `reports/*.csv` | UTF-8 BOM CSV |

### 4.9 整机生产流程（现场观察，待确认）

根据现场观察，完整生产节拍为：

1. 工人将若干长金属管放上有轻微坡度的上料台，管料下滚并自动排成平行的一根根。
2. 抬升机由电磁阀控制多个气缸同时上升，抬起一根管料并滚落到等料台。
3. 等料台二次抬升，将管料送至送料台。
4. 芯棒机将芯棒插入管料内部，起支撑作用，防止折弯过程中严重变形。
5. 送料台将管料待折弯部分送到折弯机并校准定位。
6. 折弯工艺由 PLC 电气工程师写在 PLC 中；上位机主要下发开始指令并检测反馈信息。
7. 折弯过程中半弯支撑平台和摆臂托举平台同步托举管料，防止重力下垂变形。
8. 折弯完成后，接料平台移动到折弯机正前方；夹具松开，送料平台继续送出剩余物料。
9. 接料平台接住成品管并横向移动到下料区。

当前程序仍保留“送料 → 抵料 → 折弯 → 回退”的 3D 折弯演示；同时已新增只读的整机工序状态模型、服务和“生产流程”监控页面，可根据 PLC 反馈显示上料至下料的当前阶段、节拍、激活信号与阶段历史。该服务不控制机构。原则是：**PLC 主控自动工序，上位机负责参数/配方下发、有限指令、状态反馈显示、报警归档、历史与报表**。详细流程、待确认点和检查项见 `docs/需求与假设.md` 与 `docs/联调检查表.md`。

---

## 5. 构建与运行

### 5.1 环境要求

- .NET 10 SDK
- Windows（WPF 项目）
- 可选：Visual Studio 2022+ 或 JetBrains Rider

### 5.2 构建

```powershell
dotnet build HangRuiWpfSolution2.slnx
```

### 5.3 运行

```powershell
dotnet run --project HangRuiBendApp/HangRuiBendApp.csproj
```

或直接运行：

```
HangRuiBendApp\bin\Debug\net10.0-windows\HangRuiBendApp.exe
```

### 5.4 无 PLC 演示流程

1. 启动应用，使用默认账户登录（如 `admin` / `123456`）
2. 进入“系统设置”
3. 在“离线模拟”选择场景并点击“启动模拟”
4. 切换到“运行总览 / 报警中心（实时与历史、统计分析）/ 通信诊断（分系统监控页签）”查看联动效果
5. 选择“急停报警”或“系统故障”可触发报警弹窗与归档
6. 选择“恢复正常”或停止模拟结束演练

### 5.5 现场部署

正式部署到工控机时，建议使用 Release 发布包，并部署到可读写目录（如 `C:\HangRuiBendApp\`）：

```powershell
dotnet publish HangRuiBendApp/HangRuiBendApp.csproj `
  -c Release `
  -r win-x64 `
  --self-contained false `
  -o C:\Deploy\HangRuiBendApp
```

目标机需要安装 .NET 10 Desktop Runtime。发布包应包含 `HangRuiBendApp.exe`、依赖 DLL、`plctags.json`、`limits.json` 与 `taglibrary/*.json`。

现场配置文件、PLC 参数、用户权限、配方、备份升级和上线验收清单详见：

- `docs/现场部署说明.md`
- `docs/联调检查表.md`

---

## 6. 配置说明

### 6.1 PLC 连接参数

`taglibrary/connections.json` 关键字段：

| 字段 | 默认值 | 说明 |
|---|---|---|
| `ip` | `192.168.0.1` | PLC IP，现场需确认 |
| `cpuType` | `S71500` | 支持 S7200 / S7200Smart / S7300 / S7400 / S71200 / S71500 |
| `rack` / `slot` | `0` / `1` | 机架/槽位 |
| `port` | `102` | ISO-TCP 端口 |
| `pollIntervalMs` | 500 | 周期采集间隔 |
| `readTimeoutMs` / `writeTimeoutMs` | 2000 | 读写超时 |
| `autoReconnect` | `true` | 断线自动重连 |
| `reconnectBaseDelayMs` / `reconnectMaxDelayMs` | 1000 / 30000 | 重连退避范围 |
| `sourceConnectionName` / `remark` | — | 原始连接名与备注，保存时保留 |

### 6.2 限位参数

`limits.json` 默认值：

| 参数 | 值 |
|---|---|
| `maxPressure` | 25 MPa |
| `maxY1Position` | 500 mm |
| `maxXPosition` | 1200 mm |
| `maxBendAngle` | 180° |
| `maxAngleDeviation` | 10° |

### 6.3 点位库现状

- `plctags.json`：30 点，供当前运行采集、状态判定、报警与趋势使用
- `taglibrary/tags.all.json`：1309 点全量资产库
- `taglibrary/groups.json`：29 个分组，包含 P2IO表、P1IO表、固定平台、电棍筒、上料气缸控制、XYB气缸、弯曲数值、使能、测量反馈等
- `tools/Import-TagLibrary.ps1`：从原始表格导入生成点位资产库

### 6.4 推弯补偿配置与公式

数据库 `Recipes` 表中推弯补偿相关字段：

| 字段 | 说明 |
|---|---|
| `BendMode` | 弯曲模式：`Push Bending` 或 `Pull Bending`（中文界面显示“推弯”/“拉弯”） |
| `BendRadius` | 折弯半径，同时作为补偿公式中的 `R`（mm） |
| `CompensationD1` / `CompensationD2` | 两次实测跨度（mm） |
| `CompensationMeasurementSpan` | 两次测量截面间距 `L`（mm） |
| `CompensationAngleDegrees` | 计算得到的角度补偿（°） |
| `PushStrokeCompensation` | 计算得到的额外推折长度（mm） |
| `IsCompensationCalculated` | 补偿结果是否有效 |
| `CompensationCalculatedAt` | 最近一次补偿计算时间 |
| `Steps[].Compensation` | 推弯模式下同步保存额外推折长度（mm） |

计算公式（对应现场工程师给出的 `L = L' + R × ArcFan((D2 - D1) / L1)`）：

```text
Δθ = atan((D2 - D1) / L)          // 单位：弧度
Δθ_deg = Δθ × 180 / π             // 单位：°
ΔL = R × Δθ                       // 额外推折长度（mm）
补偿后推弯行程 = 理论推弯行程 + ΔL
```

假设说明：`ArcFan` 按反正切 `atan` 实现；`R` 由使用者在配方中填写（弯模半径、中性层半径或中心高需按现场约定统一）；若现场确认 `ArcFan` 为 `asin` 或 `R` 另有定义，只需调整 `BendCompensationService`。

### 6.5 本地数据库配置

本地 SQLite 数据库默认位置：

```text
data/hangrui.db
```

数据表：

| 表 | 说明 |
|---|---|
| `Users` | 用户账户、角色、启用状态 |
| `Recipes` | 配方关键字段与完整 JSON |
| `OperationLogs` | 操作日志 |

首次运行时：

- 数据库为空会自动表初始化
- 用户数据从旧 `users.json` 迁移
- 配方数据从旧 `recipes.json` 迁移
- 操作日志从旧 `logs/operation.log` 迁移
- 迁移完成后，程序优先使用数据库，JSON/文本文件仅作为兼容来源保留

### 6.6 界面语言配置

运行目录 `ui-settings.json` 示例：

```json
{
  "Language": "en-US"
}
```

- `en-US`：英文界面（默认主语言）
- `zh-CN`：中文界面
- 也可以直接在“系统设置 → 界面语言”中切换，无需手工修改文件

---

## 7. 验证方式

当前项目主要通过以下方式验证：

1. 编译检查：`dotnet build HangRuiWpfSolution2.slnx`，要求 0 警告 0 错误
2. 启动检查：确认主窗口正常创建、无异常退出、崩溃日志未新增
3. UI 自动化导航检查：使用 Windows UI Automation 点击导航项，确认页面可正常打开
4. 业务联动检查：
   - 离线模拟正常运行不误报
   - 急停场景触发 `Fault Alarm · E-STOP`（英文）/ `故障报警 · E-STOP`（中文）弹窗
   - 历史数据文件生成
   - 报警中心「统计分析」页签显示统计范围、MTTR/MTBF 与分布表格
5. 多语言检查：
   - 系统设置切换中英文立即生效并写入 `ui-settings.json`
   - 全部 19 个页面在英文模式下无中文残留
   - 下拉选项、报警弹窗、模拟状态消息与操作日志同步翻译
   - 切回中文后全部界面恢复中文
6. 推弯补偿检查：
   - 新建配方未计算补偿时允许保存，推弯补偿字段写入 0
   - 输入 `L=1000`、`D1=734.9`、`D2=735.2`、`R=417.75`，计算得到角度补偿 `0.0172°`、额外推折 `0.125 mm`
   - 结果写入 `recipes.json` 的配方字段与选中工步 `Compensation`
   - 修改 `D2` 后补偿自动失效并要求重新计算
   - 英文界面下补偿界面、计算消息无中文残留
7. 工序状态检查：
   - “生产流程”页面可正常导航打开
   - 未收到候选点位时阶段为“未知”
   - `循环使能` / `模弯激活` 等反馈激活时进入“折弯执行”
   - `支撑跟随` 激活时保留折弯阶段并记录支撑信号
   - 生产数量增加且无活动信号时进入“单件完成”
   - 新一轮上料信号进入“上料排料”，急停进入“故障暂停”
   - “导出阶段报表”生成 `reports/production-stage-report-*.csv`
8. 用户管理检查（系统设置 → 用户管理页签）：
   - 管理员可新增、修改、启用、停用和删除账户
   - 编辑用户时密码留空可保持原密码
   - 删除和停用操作有二次确认
   - 当前用户、最后一个管理员受到保护
   - 用户变更写入数据库 `Users` 表，操作日志写入数据库 `OperationLogs` 表
9. 基础回归检查：
   - 运行 `dotnet run --project HangRuiBendApp.Tests/HangRuiBendApp.Tests.csproj`
   - U 型路径两腿等长、补偿公式、翻译重复 Key、数据库每日备份均通过
   - 启动后检查 `data/backups/` 是否生成当日数据库备份

---

## 8. 当前假设与待办

### 待现场确认

- 真实 PLC 的 IP、CPU 型号、机架/槽位、端口
- 运行点位 30 点的地址、类型、读写属性与工程量换算
- 限位值（压力/行程/角度/偏差）
- 故障码表含义
- 折弯流程真实时序与机构动作
- 全量 1309 点接入与分组核对

### 尚未实现/后续可做

- 深色/浅色主题切换
- 报警提示音开关与音量配置
- 更细粒度的画面级权限与危险操作二次确认
- 有限指令下发与阶段耗时报表（工序状态模型和监控画面已实现，待点位与控制边界确认）
- PLC 写入安全策略与写操作审计完善
- 阶段 4 现场联调：真实 PLC 连接、全量点位核对、读写测试、趋势与报警联动验证
- 生产/设备类扩展报表模板
- 按需为 CSV 报表增加中文导出选项（当前 CSV 固定输出英文源，界面已支持中英文切换）

---

## 9. 相关文档

| 文档 | 内容 |
|---|---|
| `docs/替代WinCC总体规划.md` | 替代 WinCC 的总体目标、阶段规划与技术选型 |
| `docs/架构说明.md` | 面向新人的分层说明与关键调用链 |
| `docs/需求与假设.md` | 点位、连接参数、限位、故障码、完整工序、推弯补偿与几何假设 |
| `docs/真实点位表分析.md` | 真实点位表结构与分组分析 |
| `docs/联调检查表.md` | 现场联调核对清单、整机工序核对与试弯记录 |
| `docs/现场部署说明.md` | Release 发布、工控机安装、配置、验收、备份升级与上线清单 |

---

## 10. 文档同步规则

每次对项目进行以下变更时，必须同步更新本 `README.md` 与相关 `docs/*.md`：

- 新增或修改功能页面、导航入口、服务接口与实现
- 调整项目结构、依赖包、目标框架
- 新增或修改配置文件、数据文件、日志目录
- 调整权限、报警、历史、报表、模拟等业务规则
- 修复影响使用方式或已知限制的问题
- 新增验证方式、部署说明或现场联调结论

更新时请保持“实现与文档一致”，并在必要时更新文档顶部的更新时间。
