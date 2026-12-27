# 潜伏期 · 夜班

**INCUBATION 3.1**　｜　48 小时创作命题「我爱你」　｜　第一人称科幻悬疑游戏

雨下到第七天，你接到一纸调令，前往第七环区传染病医院支援夜班。你是值班医生，工号 0712。早上六点交班前，你要完成三例干预。

003 号床的病人敲了敲玻璃。“我想睡一觉。你能帮帮我吗？”

## 开始游戏

每次启动时，黑屏上会先出现一段竖排文字。按从右到左的顺序读，每列从上往下。文字出完后会自动进入标题菜单。按空格或 Esc 可以跳过，游戏中返回标题时不会重播。

Windows x64 版请完整解压 `Incubation-Win64.zip`，双击 `Incubation/Incubation.exe`。保留同级的数据目录和运行库。中文配音与简体中文字幕随游戏提供，游玩无需联网、登录或安装语音模型。

从护士站往里走，长廊与窗外环道平行，右手边有两段落地窗。这一层全长约 67 米，共 12 间病房，含封存的旧区。003 和 009 隔廊相对，旧区紧挨 003，017 在最深处右侧。

接诊时请留在走廊。沿地面的分岔线找到观察窗，用对讲机问诊，在窗边分机上远程干预。隔离门始终闭锁。

| 操作 | 按键 |
| --- | --- |
| 移动、跑步、蹲下 | WASD、按住左 Shift、C 或左 Ctrl |
| 环顾、近看 | 移动鼠标、按住右键 |
| 调查与操作 | 对准目标按 E 或鼠标左键。出现「按住」时保持到进度条填满 |
| 操作终端 | 用鼠标点选、拖动或长按。比对波形时，上下方向键选轨，左右方向键微调 |
| 略过当前普通对白 | 空格 |
| 跳过开场序章 | 空格或 Esc |
| 夜班随记、暂停 | Tab、Esc |

### 读信与查阅记录

听见医生的心声时，可以继续走动、跑步和转向。看物件特写时，移动或转动鼠标就能回到第一人称视角。走到目标附近可以继续听，出现「略过心声」提示时按住 **E** 可以直接操作。

调令、交班记录和来信都从抬头读到落款。按 **E** 或点击纸页下方的提示继续。多页信件可按 **←** 或点「上一页」回读。遇到需要做决定的便笺，请点击纸页下方的选项。纸页会一直停在当前画面，等你翻页。

在 009 观察窗外的读档抽屉调阅旧住院部索引。点「前一份」或「后一份」切换登记，点「重读回信」查看线索。选好后按 **E** 或点「调取这份登记」。

按 **Tab** 打开「夜班随记」，默认翻到最新一页。点「翻到信件」可重读已收好的信件副本，用 **← / →** 翻页。副本只供阅读，重读不会重新签字、操作设备或改变选择。点「回到随记」返回笔记，再按 **Tab** 合上。

### 存档与设置

3.1 沿用 3.0 的存档，与 2.1 分开保存。正常游玩时，每章开头和第七章中途自动存档。「继续」从最近的存档点恢复。

在标题或按 **Esc** 打开的暂停菜单里点「章节选择」，首次游玩即可进入全部七章和尾声。点击章名或按 **1–8**，也可以用下方的快捷入口直接进第七章档案库。选章后可按顺序玩到结局，「本章重来」会恢复本次进入该章时的状态。选章游玩不会覆盖「继续」的存档。

设置可调总音量、配音音量、音乐音量、转身灵敏度、字幕大小、方位提示、镜头晃动和全屏显示。

原创钢琴配乐[《交班前》](Assets/Resources/Music/BeforeHandover.wav)由 OpenAI Sound 生成并经剪辑。音乐默认音量为 65%，对白和广播期间会自动降低。在设置里将音乐调至 0%，仍可听到配音、脚步和环境音。

游戏包含暗场、红光巡检、追逐、警报声、突然静音及涉及丧失的情节。疾病、机构与干预流程均为虚构。

## Unity 工程

解压 `Incubation-Unity6.zip`，在 Unity Hub 添加包含 `Assets`、`Packages` 和 `ProjectSettings` 的 `Incubation` 目录。项目使用 Unity **6000.7.1f1**、URP **17.7.0** 和 Input System。首次导入可能需要下载 Unity 包。

1. 打开 `Assets/Scenes/Overture.unity` 并播放。医院、连廊、住宅、运送层与档案库会在运行时按章节加载和布置。
2. 制作 Windows 版时，安装对应编辑器的 Windows 构建支持，选择菜单 `Incubation/Windows x64`。程序输出到 `Build/Incubation/`。
3. 如需重建场景入口，菜单 `Incubation/Prepare scenes` 会重写六个场景、导演预制体和构建列表。已有手工修改请先保存副本。

| 位置 | 内容 |
| --- | --- |
| `Assets/Runtime/RainGame.cs`、`NightShift.cs`、`Recall.cs` | 章节、进度、交互流程和演出 |
| `Assets/Runtime/Pages.cs`、`Correspondence.cs`、`Annals.cs` | 纸页、信件、住院登记、夜班随记与历史档案 |
| `Assets/Runtime/Review.cs`、`Custody.cs` | 职工检测、病案封面、调阅申请与尾声演出 |
| `Assets/Runtime/Clinical.cs`、`WorkDesk.cs` | 波形比对、历史样本、干预与童年画作 |
| `Assets/Runtime/Ward.cs`、`Observation.cs`、`RoomLayer.cs` | 病区建筑、房号与观察窗位置、窗外环道朝向。病区标牌统一使用 Slate 黑体，按房号、方向、门窗和设备分四档字号 |
| `Assets/Resources/RingDeck.shader` | 病区通过 `_WardFinish` 设置浅灰绿地坪和警报灯色。室外连廊、档案库和运送层沿用各自的地面材质 |
| `Assets/Runtime/Ring.cs`、`Vault.cs`、`House.cs` | 环城连廊、地下档案库与原住所 |
| `Assets/Runtime/Transit.cs`、`Pursuit.cs` | 病区追捕、运送层、巡检与重试点 |
| `Workshop/night.txt`、`Assets/Resources/Cues.json` | 含结局的对白原稿与运行时字幕 |
| `Workshop/Performance.json` | 按演出顺序排列的配音表。章节以 `chapter` 字段为准，台词沿用原编号 |
| `Assets/Resources/Dialogue/`、`Notices/Dialogue.tsv` | 按对白编号存放的 152 条中文配音与校验表 |

## 发行检查

在工程根目录用 Python 3.11 或更新版本运行。下列两条命令只检查文件，不生成压缩包。

```powershell
python Workshop/package.py project --check
python Workshop/package.py win --check
```

第二条需要已有本次 Windows 构建。去掉 `--check` 可分别生成工程包和 Windows 包。直接执行 `python Workshop/package.py` 会生成两者。压缩包及同名 `.sha256` 校验文件位于 `Release/`。资源或脚本有变更时，先重新构建播放器。

打包脚本按清单收录工程和制作工具，核对字幕、演出表、配音文件及其 SHA-256。正式包要求所有录音齐全。录音未齐时可为内部测试追加 `--allow-pending`，输出文件名会加上 `-Preview`，包内说明会列出待录数量。原始录音、语音模型、开发环境、缓存和运行截图不随包分发。

### 制作与验证工具

- `Workshop/Run-Windows.ps1 -Route main` 和 `Workshop/Run-Windows.ps1 -Route alternate` 启动本地 Windows 构建，分别测试正常操作及误操作后的恢复流程。脚本把运行记录写入 `Proof/`，并调用 `verify_run.py` 核对。文件检查不能代替实际游玩。
- 装有 Pillow 时，演练后可运行 `python Workshop/verify_paper.py main alternate`。脚本会逐页检查信件、便笺和登记存根的正文是否只缩进首行、是否在页边前提前断行，并核对回读画面和签署、查档顺序。并排版本请用 `python Workshop/verify_paper.py Night-3.1/main Night-3.1/alternate`。
- `python Workshop/voice_release.py --require-all` 读取成品 WAV 和校验表，生成配音压缩包和离线试听页。无需重新合成语音。
- `Workshop/master.py` 用 NumPy 与 SciPy 处理录音，`Workshop/crayon.py` 用 Pillow 与 NumPy 生成完整的童年蜡笔画。工程已包含成品资源，正常运行无需执行这些脚本。

## 制作与来源

《潜伏期》创作组负责故事与概念设计，Codex 协作完成美术、程序和演出。角色、终端、档案录音和开场广播使用本地 Qwen3-TTS-12Hz-1.7B-VoiceDesign 合成的虚构声线。环境广播另有 OpenAI Sound 生成的素材。

音效录音、改编与署名见 [来源说明](Notices/来源说明.txt)、[素材清单](Notices/Inventory.tsv) 和 [环境实录](Notices/环境实录.txt)。Noto Sans SC 与 Noto Serif SC 的字体许可原文随工程和游戏保留在 `Notices/`。

## 发行版复测

在本机工程根目录运行以下命令。每次演练会启动实际打包后的游戏，检查通关事件、交互画面和语音资源。最后两条命令会通过 Unity 内部音轨检查黑屏处的停顿，不读取麦克风。

```powershell
./Workshop/Run-Windows.ps1 -Route main -Graphics d3d12
./Workshop/Run-Windows.ps1 -Route alternate -Graphics d3d11
./Workshop/Run-Windows.ps1 -Route main -TeacherCheck
./Workshop/Run-Windows.ps1 -Route main -HomeCheck
./Workshop/Run-Windows.ps1 -Route alternate -HomeCheck
./Workshop/Run-Windows.ps1 -Route main -WardCheck
./Workshop/Run-Windows.ps1 -Route alternate -WardCheck
./Workshop/Run-Windows.ps1 -Route main -SoundCheck
./Workshop/Run-Windows.ps1 -Route alternate -SoundCheck
```

主线音轨检查还会单独导出一段游戏内对话，写入 `Proof/mix-main/Proof/Archive.wav`。要在旧版仍运行时并排测试，可在 Unity 批处理调用 `Edition.Windows` 时加入 `-parallelPlayer`。随后对打包脚本和实机预览脚本使用 `--parallel-player`，对演练脚本使用 `-ParallelPlayer`。并排版本单独写入 `Build/Night-3.1/` 和 `Proof/Night-3.1/`。

`-TeacherCheck` 单独演练第三章，核对 009 读信、查档、医生念出签收回执和分机干预的顺序。加上 `-Route alternate` 可以检查选错后重试的流程。

`-HomeCheck` 单独演练第五章。主线查看袖口后走到门边，另一条路线直接收画，并在门外先检查水管。两条路线都会核对查看墙面、敲两下和听到一声回应的顺序。

`-WardCheck` 从第六章的 017 病房开始，核对出口复检、警报、收容机出动、冲向货梯和 B1 运送层逃脱。加上 `-Route alternate` 会在复检口停留至被抓，再从病区入口重试。

## 章节与操作提示

<details>
<summary>展开查看完整流程与结局（含剧透）</summary>

游戏有一个结局。常规演练（`main`）从第一章连续接诊到第二章，签收医院转录的副本，尾声里口袋中的副本会再响一次。另一轮演练（`alternate`）会检查第二章重进时的 003 窗口位置，交回副本销毁，故意试错、回读信件、在追捕中重试，并撤回查档申请后重新签署。

| 章节 | 值班事项 |
| --- | --- |
| 第一章　夜班调令 | 领取调令后可以立即动身。医生在连廊上想起自动运转的城市和自己按部就班的生活。入口刷腕带，终端播报完交班信息后，边走边听他回想病例。到走廊左侧的 003 观察窗，接通对讲机。 |
| 第二章　一件外套 | 在 003 窗下的分机查阅交班记录，定位录音第三次播放的起始时间。听完妻子托他带外套的留言，在分机上对齐两句话各自引起的反应，找出共同刺激源。干预后自动重放这条留言复检。 |
| 第三章　旧住院部 | 009 昨天备课时意外收到八封旧信，昨晚开始失眠。打开她窗下的读档抽屉，按信件数量和印章查找旧住院登记，帮她查清下一期校刊是否送达，再到分机比对原信和签收回执。 |
| 第四章　第七个孩子 | 在回收柜决定是否保留 003 的转录副本。017 认出医生，提起十七天前翻出的画。回护士站对照调令和旧监护卡，核对两人的编号。 |
| 第五章　墙的另一边 · 铁盒 | 回到 26–08，去儿童房拉出床下的铁盒。画里的孩子穿着盒中那件红外套。按 E 看看放长的袖口，或直接收好画。 |
| 第五章　墙的另一边 · 敲墙 | 到儿童房门边查看墙上的两道圆痕。在七岁那年的雷雨夜敲两下墙，听听回应。回到现在，绕到门外，按高度和离门框的距离找到另一侧的敲痕。 |
| 第六章　第三例干预 | 在 017 观察窗外展开画纸。她看着画里一大一小两只风车，说起想换医生的原因。在窗边分机完成干预，敲两下玻璃，沿长廊返回病区出口，在黄色的「离区复检」机上刷腕带。阳性警报响起时，收容机从护士站对面出动。按住左 Shift 沿青色箭头跑回 017 旁的走廊尽头，对准货梯左侧的「紧急降层」开关，按住 E。被抓后从复检口附近重试。 |
| 第七章　封锁 | 按住左 Shift 跑到黄黑闸门，扳动左侧手柄。走进巡检区后，站在运送车背后，看到「已遮挡」再等红光熄灭。趁换位跑向下一辆车，最后拉开右侧检修闸。被定位会退回当前路段。 |
| 第七章　档案库 | 脱离追捕时会自动存档。读值班台的便笺，听两侧柜架上的录音，到读卡器复原纸签。找出同一台机器上一月四日初诊、四月四日复诊的记录。到档案台听完告知，按住 E 或签署区确认调阅。若撤回，可先在读卡器复查索引，再向档案台申请。 |
| 第七章　旧病历 | 读完 2031 年的医生来信，放映两次问诊。沿拨款记录查找立法文件，用现行标准复测当年的样本。读到封底后回档案台查看 017 最后一次签退的存根，再把画翻过来。 |
| 尾声　最后的复检 | 用内线呼叫 017。收容机找到医生后，视角转到病床上。床边的医护人员提问并启动治疗，整个过程无需操作。黑屏后，同一个问题会再问一遍。留意医生前后两次的回答。 |

</details>
