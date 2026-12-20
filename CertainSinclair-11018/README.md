# 某个辛克莱 · Certain Sinclair (11018) — BepInEx v2.28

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

## 下载完整整合包
请前往 GitHub **Releases** 下载 **`CertainSinclair-v2.28`** 发行版附件：

| 项目 | 信息 |
| --- | --- |
| 附件文件名 | `CertainSinclair_BepInEx_v2.28.zip`（解压后目录名为 `某个辛克莱_BepInEx_v2.28`） |
| 大小 | `90,753,730` 字节（约 `86.5` MB，354 个文件，含 `Source/` 55 个文件） |
| SHA256 | `88C0DA71777CC73704DD6E9F4CC1AD6E6A0DEEB286183D391A02A655E24B8C7C` |

> 说明：公开版压缩包与本目录中的 `Source/common.py`、`Source/tests.py` 已剥离开发机本地路径（改为可选环境变量 `CS_EXT_MAPPING` / `CS_EVADE_PREVIEW_DIR`），`Release.sha256` 已按公开版内容重算；`Source/audit.json`、`tests.json`、`build.json` 为脱敏前离线构建回执，保留原样以供对照，运行时插件 DLL 与 `changes.json` 未做任何改动。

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
- **修改过语音配置怎么卸载**：若自行改过 `BepInEx\plugins\CertainSinclair\Voice\mapping.json`，请先备份个人文件，再用整合包 `data\Voice\mapping.json` 还原后再双击 `卸载.cmd`。
- **如何开关控制台黑框**：编辑游戏目录 `BepInEx\config\BepInEx.cfg` 中 `[Logging.Console]` 下的 `Enabled`（`true` 开启 / `false` 关闭）；运行日志始终记录在 `BepInEx\LogOutput.log`。
- **游戏大版本更新后**：若缓存变动导致检查不通过，请先停止安装/卸载，切勿删除备份目录或强行覆盖。
