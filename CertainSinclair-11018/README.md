# 某个辛克莱 · Certain Sinclair (11018) — BepInEx v2.28.1（预发布）

> **联合创作｜Only.My.Railgun × Gemini × ChatGPT**  
> - 主创与美术指导：`Only.My.Railgun`  
> - AI 联合开发：`Gemini（Antigravity）`、`ChatGPT（Codex）`  
>
> **适用目标**：*Limbus Company* · 醉手辛克莱（ID `11018`）  
> **Mod 类型**：纯本地外观、演出、界面与语音替换（**零战斗数值与机制修改**）

## 项目主页与版本更新
- 项目主页：https://github.com/Only-My-Railgun681/Limbus-Company-Skin-Mods
- 最新版本下载：https://github.com/Only-My-Railgun681/Limbus-Company-Skin-Mods/releases
- 问题反馈与建议：https://github.com/Only-My-Railgun681/Limbus-Company-Skin-Mods/issues

## 免责与版权声明
- 本 Mod 为**免费分享**作品，严禁任何形式的倒卖、付费搬运、商用或二次打包收费。
- 转载请注明出处与联合署名（**Only.My.Railgun × Gemini × ChatGPT**）。
- 本包不修改任何战斗数值、技能机制或联机数据。
- 实际游玩表现受游戏版本更新影响，请以实机体验为准。

## [v2.28.1 过场修复 · 预发布](https://github.com/Only-My-Railgun681/Limbus-Company-Skin-Mods/releases/tag/CertainSinclair-v2.28.1)

「真-真镇终斩」或「醉睡浪浪·星」借用 9-43 过场后，部分关卡的敌方转阶段可能错播学徒与大师。现在优先保留关卡已选的过场，遇到占用时改用普通战斗演出。技能结束、打断和启动失败时会清理自己临时选中的场景。仅更新 `CoinShowcase.dll`，其余 6 个插件及资源不变。

**兼容性提醒**　仅供能正常加载 BepInEx 的环境测试。12 月 24 日游戏更新后，本机隔离启动未生成 BepInEx 日志，尚未完成应龙实战复测。本次未更换加载器。

- 在 [预发布附件](https://github.com/Only-My-Railgun681/Limbus-Company-Skin-Mods/releases/tag/CertainSinclair-v2.28.1) 下载 `CertainSinclair_BepInEx_v2.28.1.zip`（90,683,482 字节，355 个文件），解压后为 `某个辛克莱_BepInEx_v2.28.1`。
- SHA-256 为 `FDC65C758572202822631C1008426EF0E5B1544CD08C6193BDAB8D0FC0272A03`。
- 用 LMM 安装的玩家请退出游戏，用新 ZIP 原位更新并部署。用脚本安装的玩家请先用**旧包**的 `卸载.cmd` 卸载，再用新包安装。不要直接覆盖 DLL，旧版卸载程序会校验文件。旧版校验失败时请保留备份，停止操作。

### 验证范围

原版 v2.28 在新增的 4 组离线回归中均能复现异常。v2.28.1 通过 38 组演出测试，覆盖关卡连续两次转阶段、技能取消、选片异常和播放权中途转移。编译使用 v2.28 所用的互操作程序集。启动日志中应看到 `v2.28.1 ready | stage cutscene guard`。若没有新的 BepInEx 日志，请先确认加载器已启动。

可用 PowerShell 7（设置 `FS_PWSH`）、Python 3 和 .NET 6 运行 `python Source/coin/hotfix.py <原版v2.28解压目录> <BepInEx/interop目录> <独立输出目录>`，校验原始源码、检查 Harmony 声明并构建单个演出插件。`Source` 中整套构建脚本及旧版 JSON 回执保留作 v2.28 历史参考。若需旧版整合包，请查看 [v2.28](https://github.com/Only-My-Railgun681/Limbus-Company-Skin-Mods/releases/tag/CertainSinclair-v2.28)。

## 包含内容
1. **立绘与卡面**：完整替换「某个辛克莱」常态与 3 破立绘（全图、详情、头像、支援图及三技能切入适配），3 破立绘保持原版等比缩放。
2. **战斗动作与演出**：
   - 常态与觉醒全套战斗动作与特效（含觉醒「心 · 解缚」、S2/S5 完整连段、S4「驱散」及常规战斗 9-43 演出与同步字幕）。
   - **人格投影适配**：投影预览固定为缠布站姿，三技能切入跟随外观，不改动原人格数值与机制。
   - **图式构筑适配**：本体每场首次 S7 使用战场版「真-真镇终斩」，S8 保留战场版演出；技能槽共鸣、蓄力、就绪与淡出完整跟随属性色，并配专属剪影闪避图标。
3. **界面与文本**：替换技能图标、技能框与中文技能名/称号（阿布拉克萨斯战车）等界面显示。
4. **语音与字幕**：替换大厅互动、战斗与演出语音（保留游戏音量与静音控制，支持自定义 `Voice\mapping.json`）。
5. **开箱即用的 BepInEx 6 前置**：
   - 裸游戏首次安装会自动装入配套 BepInEx 6 加载器，并默认关闭启动时的黑色控制台窗口。
   - 若游戏内已装有兼容的 BepInEx 6 加载器，会自动完整保留现有加载器与个人配置，绝不覆盖。

## 安装前准备
1. 将下载的 ZIP 解压到游戏目录之外的本地短路径，保持原有目录结构。
2. 确认游戏已正常退出，且已在游戏内下载原版「醉手辛克莱」外观及醉醒特效资源。
3. 若此前安装过旧版 `FutureSinclair` 整合包、分装版或散装插件，请先使用对应旧版本的卸载脚本彻底卸载，切勿强行覆盖或混装（本包安装器会自动拦截冲突插件以防双挂载）。

## 安装 / 检查 / 卸载
- **检查兼容性**：双击 `检查兼容性.cmd`（自动从 Steam 库定位游戏目录，核对加载器、冲突与缓存状态）。
- **一键安装**：双击 `安装.cmd`（自动备份两份原始缓存至 `CertainSinclair.Backup\<随机编号>`，插件安装于 `BepInEx\plugins\CertainSinclair`）。
- **安全卸载**：退出游戏后双击 `卸载.cmd`（仅移除本包插件文件并还原两份原始缓存；共享加载器、个人配置、其他角色 Mod 与原始备份均会保留）。

## 兼容性与常见问题
- **多 Mod 共存**：可与同架构 BepInEx 6 角色外观 Mod（如 `Bari10414`、`PurpleTear10415` 等）共用同一套加载器，互不覆盖。
- **自定义语音配置**　卸载前可先自行备份。脚本卸载会另存修改过的 `Voice/mapping.json`。
- **如何开关控制台黑框**：编辑游戏目录 `BepInEx\config\BepInEx.cfg` 中 `[Logging.Console]` 下的 `Enabled`（`true` 开启 / `false` 关闭）；运行日志始终记录在 `BepInEx\LogOutput.log`。
- **游戏大版本更新后**：若缓存变动导致检查不通过，请先停止安装/卸载，切勿删除备份目录或强行覆盖。
