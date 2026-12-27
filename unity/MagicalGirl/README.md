# MagicalGirl：Unity 导入说明

适用 Unity 2022.3 LTS 和 Unity 6，渲染管线为 URP。

## 三步装好

1. 新建或打开一个 **URP** 工程（模板选 *Universal 3D*）。
2. 把整个 `MagicalGirl` 文件夹拖进 `Assets`，等导入和编译结束。
3. 点菜单 **Tools > Magical Girl > Build prefab**。

结束后文件夹里会多出 `MagicalGirl.prefab`、`MagicalGirl.controller` 和 `Materials/`。把预制体拖进场景，按 Play，她会播放待机动作。

文件夹名 `MagicalGirl` 不要改：导入设置靠路径里的这个名字识别自己的文件。放在 `Assets` 的哪一层都可以。

## 预制体里有什么

- **外层空物体**：移动、转向、挂角色控制器都用它。
- **Model**：模型本体，带 Animator、三级远景（LODGroup）和三个脚本。
  - **Helper Bones**（`MagicalGirlRig`）：弯肘、勾脚、前臂扭转、裙子跟腿、手靠近后腰时蝴蝶结让开、抬臂时胸衣的拉褶。面板里的 `Look X`、`Look Y` 是眼神，−1 到 1，都是 0 时眼睛听动画的。**不要去掉**，否则弯肘 120° 时肘部会细到四成左右。
  - **Face**（`MagicalGirlFace`）：换表情写 `GetComponent<MagicalGirl.MagicalGirlFace>().Set("joy", 1f)`，数值 0 到 1，`Clear()` 全部收回。几个表情可以同时开：说话的口型会接管微笑，眨眼会接管瞪眼，规则和 Blender 工程里一样，不会把嘴或眼皮叠坏。动画里的眨眼照常播放。它也负责把表情同步到远景级的脸。用口型同步插件直接写网格时，把 `Mix Everything` 勾上。
  - **Swing**（`MagicalGirlSpring`）：双马尾、鬓发、呆毛、飘带和裙摆的惯性。想用 Magica Cloth、Dynamic Bone 之类的插件，关掉它换上即可。
- **法杖**（右手）和**头冠**（头上）：已经摆好位置，默认隐藏，勾选激活就出现。拿法杖时配合 `Hero` 动作，那个动作的右手是握拳的。

## 换别的动作

- 骨骼类型是 Generic。动作里只要有身体骨骼就行，辅助骨由脚本每帧算出。
- 裙子默认是 Auto：动作自己带裙骨动画时用动作的（附带的 Idle 和 Twirl 就是），没有时由脚本让裙子跟着腿走。
- 要用 Humanoid 动作：选中 `Models/MagicalGirl.fbx`，Rig 改成 Humanoid，再进 Configure 检查一遍映射。休息姿势是 A 字形，需要在 Configure 里点一次 *Enforce T-Pose*。导入脚本只在文件第一次进来时设置参数，之后在面板里的改动会保留。
- 不要打开 *Optimize Game Objects*，脚本需要找到骨骼。
- Animator 的更新方式用 Normal。改成 Animate Physics 时，动作自带的裙子动画会被脚本的结果盖掉。

## 材质

着色器在 `Shaders/`，菜单名 *Magical Girl/Toon*。参数按 Blender 里的效果配好，场景光相关的几项可以按关卡调：

| 参数 | 作用 |
|---|---|
| Take on the light's colour | 受场景光颜色影响多少，默认 0.5 |
| Ignore the light's brightness | 场景变暗时角色保留多少亮度，默认 0.35 |
| Received shadow | 接收阴影的深浅，默认 0.8 |
| Width in metres / Never thinner than | 描边宽度，远处最细多少像素（撑粗多少就同比变淡，远看不会发黑） |

画面不对时先看这三处：

- 工程的颜色空间要是 Linear（URP 模板默认就是）。
- 描边没有出现：把 URP Renderer 的 *Depth Priming Mode* 设为 Disabled。描边不在深度预通道里，开着会被挡掉。
- 描边有锯齿：在 URP Asset 里开 MSAA 4x，或给相机开 SMAA。Unity 6 不要用 TAA：这套着色器没有运动矢量通道，角色动起来会拖影。

贴图通道：

| 贴图 | 内容 | sRGB |
|---|---|---|
| `_BC` | 颜色 | 开 |
| `_SC` | 同一处在阴影里的颜色 | 开 |
| `_N` | 法线，OpenGL 方向 | 按法线贴图导入 |
| `_P` | R 金属，G 高光，B 遮蔽，A 光滑 | 关 |
| `_CT` | R 明暗交界的位置，G 交界的软硬，B 边缘光，A 交界处的暖色（0 表示不受光，如眼睛和线条） | 关 |
| `_SH` | R 手绘的明暗偏移（0.5 为中性），G 开阔程度 | 关 |

FBX 的顶点色 `ToonCtrl`：G 是描边宽度（1 = 1.376 毫米，0 = 不描边），A 是表面种类（0 头发，0.5 丝袜，1 其他）。第二套 UV 存的是描边用的平滑法线，不是光照贴图 UV。

有三个形态键没有自己的滑块，由 Face 组件按规则写入：`blink_sad`、`blink_angry` 是难过和生气时闭眼的修正，`tongue_out_inner` 是舌头本身（要等嘴唇让开才伸）。自己写权重时，单开一个表情可以不管它们，`tongue_out` 开满时把 `tongue_out_inner` 也开满。

脸部网格另有两个材质槽：`MG_HairShadow` 是刘海落在脸上的影子，`MG_BrowOver` 让眉毛透过刘海显示。

不用 URP 时，`_P` 可以直接当标准材质的金属度/光滑度贴图（R 金属，A 光滑），着色器要自己重写，核心公式都在 `MagicalGirlToonCore.hlsl` 里，不依赖任何引擎函数。

## 平台

面向 PC 和主机，着色器要求 Shader Model 4.5（GLES 3.1 级别），不支持 WebGL2 和很老的手机。脚本每帧解一次辅助骨和摆动，一两个角色没有问题；场景里要放很多个时，远处的可以关掉 **Swing**。

再次点 *Build prefab* 会重写预制体，材质里改过的数值会保留。

## 已经验证的和没有验证的

做这个包的电脑上没有安装 Unity，所以：

- **验证过**：驱动脚本用系统的 C# 编译器编译，在 40 个姿势下和 Blender 逐根骨头比对，表情规则用 107 组滑块比对；三段动画用另一套 FBX 读取程序逐帧读出，和 Blender 比对；着色器对照 URP 官方源码（2022.3、6000.0 和最新版）用两种编译器编译；用导出的模型、贴图和同一份着色器代码离线渲染，和 Blender 的画面对照。
- **没有验证**：在 Unity 编辑器里真正导入、运行菜单、进入 Play。编辑器脚本用到的接口逐个查过 Unity 公开的 2022.3 和 6000.0 源码，都存在且没有弃用，但没有实际跑过。如果第 3 步报错，把 Console 里的红字发给我就能改。

表情的法线是导入时重新计算的。如果做表情时脸上出现奇怪的明暗，选中 `Models/MagicalGirl.fbx`，把 *Blend Shape Normals* 改成 None。

## 许可和来源

按 CC BY-NC 4.0 发布，另有一项给个人创作者的补充许可，全文在这个文件夹的 `LICENSE`、`ADDITIONAL_PERMISSIONS.md` 和 `THIRD_PARTY_NOTICES.md`。

网格、贴图和脚本都是为这个角色单独做的，不含任何游戏文件。建模时参照过《明日方舟：终末地》官方模型的结构和比例（量过尺寸）。着色的思路参考 GitHub 上的 etxp/endfield-rossi-toon（MIT 许可）。
