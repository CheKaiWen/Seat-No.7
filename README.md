# Seat No.7 · 七号座位

> 这趟列车总会发生一点意外。幸好，7号座位永远有好运。问题是——谁该坐在那里？

Unity Game Jam 2026（主题：Lucky Number）第二款游戏。3D 座位解谜，全程鼠标操作：**安排 → 发车 → 幸运巧合**。

## 运行

打开任意场景（默认 `SampleScene`）按 Play 即可。`Boot.cs` 会在运行时生成整个游戏：车厢、乘客、窗外风景、UI、音效和背景音乐都由代码构建，场景里不需要手动摆放任何东西。

乘客默认是简单几何体（`SimpleCharacter`：豆子形身体、圆头、点眼睛，配饰取自 `Cast` 的外观表，表情靠改变眼睛和嘴的形状）。把 `CharacterBuilder.Simple` 设为 `false` 可换回建模角色：`CharacterBuilder.Chibi` 为 `false` 时是六头身二次元，为 `true` 时加载 `Assets/Resources/ChibiPassengers/` 里烘焙好的 Q 版预制体。

- `Tools > Seat No.7 > Build WebGL`：打包到 `Builds/WebGL`（gzip + 解压回退，任何静态主机都能跑）
- `Tools > Seat No.7 > Characters > Bake Passenger Models`：重新导出16位主乘客、列车员和6位背景乘客的预制体、网格、材质与8种表情。
- `Tools > Seat No.7 > Characters > Render Previews`：输出建模角色的全身与近景预览（六头身在 `ArtReview/AnimePassengers/`，Q 版在 `ArtReview/ChibiPassengers/`）。
- `Tools > Seat No.7 > Check Levels`：用求解器检查全部 16 关都能解开，并输出最佳步数
- 网页版地址参数：`?level=5` 直接进入第 5 站，`&lang=zh` / `&lang=en` 选语言，`&cam=-60,10,0.7` 设定视角（偏航、俯仰、缩放）
- 标题画面按 `Ctrl+Shift+U` 解锁全部站点（再按一次恢复）

## 规则

六个座位分两排相对：A 排面朝前进方向（地上的箭头），B 排背对。每排从窗边到门边依次是窗、中、门。座位编号 1–6，金色 7 号牌会盖住所在座位原来的号码。

| 沿途事件 | 影响 | 7号座位能化解吗 |
|---|---|---|
| 急刹车 | 松动的行李砸向下方座位；**高个子**能接住 | 能（一次） |
| 急转弯 | 低垂的吊灯只撞**高个子**的头；**晕车**的乘客必须面朝前进方向 | 吊灯能（一次），晕车不能 |
| 冷风 | 漏风窗边的**小孩**会着凉 | 不能 |
| 隧道 | 灯坏的座位变黑；**胆小鬼**身边（同排相邻）必须有人 | 不能 |
| 查票 | 持票乘客必须坐在号码相符的座位上（7号票就得坐在7号牌上） | 不能 |

- **同行**的乘客必须同排相邻；**冤家**不能并排坐，也不能面对面坐。
- 7号牌只救一次：好运用掉后，同一座位的第二次意外照样会发生。
- 拖动乘客交换座位，拖动金色 7 号牌转移好运；每次拖动算一步，撤销不计步。
- 三颗星：平安抵达 / 满足全部心愿 / 不超过最佳步数（由求解器算出）。最佳步数从 1 逐步升到 6，6 步是六人满座时的理论上限。

操作：左键拖动乘客或 7 号牌；右键拖动旋转视角，滚轮缩放，`WASD` / 方向键也能转视角，`C` 复位。快捷键：`Z` 撤销，`R` 重置，`空格` 发车，`Esc` 返回菜单；行程中 `空格` 加速。

## 代码结构

- `Assets/Scripts/Rules/`：纯逻辑，不依赖 Unity。座位关系、关卡数据（`Levels.cs`）、行程模拟（`Journey.cs`）、BFS 求解器（`Solver.cs`）。
- `Assets/Scripts/Game/`：表现层。`SeatGame` 状态机、拖放与视角，`Trip` 行程演出，`World/` 车厢、乘客、列车员、风景，`UI/` 界面，`Sfx` 程序合成音效，`Music` 程序合成的背景音乐，`Loc` 中英文本。
- `Assets/Scripts/Game/Characters/`：角色。`Cast` 是每位乘客的外观配置；`SimpleCharacter` 是默认的几何体角色；`CharacterBuilder`（及其分部）与 `FacePainter` 是保留的六头身建模版，`ChibiCharacterBuilder` 与 `ChibiFacePainter` 是保留的 Q 版。
- `Assets/Shaders/Toon.shader`：兼容 URP Forward / Deferred 的卡通渲染（两色阶明暗、边缘光、发梢渐变和头发高光；另保留可供 Renderer Feature 使用的描边通道）。
- `Assets/Resources/`：URP 材质（保证着色器进入打包）和 Noto Sans SC 字体。

车厢、窗外风景和站台都是基础几何体。
