# 魔法少女与雪夜广场

[English](README_EN.md)

![她在雪夜广场上挥手](images/cover.jpg)

一个卡通渲染的魔法少女角色，和一座会从冷色变成金色的圣诞雪夜冰场。两份都是 Blender 工程，可以分开用，也可以放在一起。角色另有 GLB、FBX 和 Unity（URP）版本。

## 文件

| 路径 | 内容 |
|---|---|
| `character/MagicalGirl.blend` | 角色主工程：骨骼、表情、布料、贴图都在文件里 |
| `character/glb/` | 通用格式，三级精度（约 15 万、8 万、3 万三角面），LOD0 带待机和转身两段动画；法杖、头冠单独成文件 |
| `character/fbx/` | 模型一个，动画两个。动画文件不带贴图，和模型一起导入 |
| `unity/MagicalGirl/` | Unity 2022.3 / 6 的 URP 包：卡通着色器、辅助骨脚本、一键生成预制体，用法见里面的 README |
| `scene/SnowSquare.blend` | 雪夜广场：冰场、圣诞树、摊位、小屋、飘雪、天空和灯光 |

需要 **Blender 5.3.1** 或更新版本，渲染引擎用 EEVEE。

## 角色

![四视图](images/character_turnaround.jpg)

![表情](images/character_expressions.jpg)

先选中 `MagicalGirl_Rig`，滑块都在 物体属性 > 自定义属性 里。

- **表情**：每个滑块拉满就是设计好的上限，几个可以叠着用。说话的口型会接管微笑，眨眼会接管瞪眼，不会把嘴或眼皮叠坏。
- **眼神**：`look_x`、`look_y`，−1 到 1。
- **动画**：`MG_Idle`（待机）和 `MG_Twirl`（转身）。另有两个定格姿势：`MG_Hero`（持杖）和 `MG_Wave`（挥手）。
- **明暗方向**：移动空物体 `MG_LightDir`，和场景灯光无关。
- **布料**：`cloth_sim` 改成 1，回到第 1 帧再播放，裙子、飘带和双马尾会动起来。
- **手肘**：前臂只用 `lowerArm` 的 X 旋转来弯，Y 是翻手腕。
- **鞋袜**：隐藏 `Boots` 可以看到穿丝袜的脚，再隐藏 `Stockings` 和 `StockingTrim` 是光脚。这部分只在 Blender 工程里有，GLB、FBX 和 Unity 版去掉了靴子里看不见的脚。

## 场景

| 冷色 | 金环铺开 | 金色 |
|---|---|---|
| ![](images/scene_cool.jpg) | ![](images/scene_ring.jpg) | ![](images/scene_gold.jpg) |

打开后按空格，会播放一段约 6.6 秒的亮灯演示：冷色、灭灯、金环从场地中心铺开、整座广场变成金色。

灯光由场景属性里的几个数值控制，可以自己打关键帧。先删掉演示用的关键帧，滑块才会停在你给的值上。

| 属性 | 作用 |
|---|---|
| `mg_full` | 总亮度 |
| `mg_off` | 冷色灯亮到多大半径（米）：95 全亮，负数全灭 |
| `mg_gold` | 金色光铺到哪里：0–8 是大树从下到上，12.9 起从场地中心往外，95 是全部 |
| `mg_lamp` | 灯泡亮到哪里，数值含义同上 |
| `mg_sky` | 天空由蓝转暖，0–1 |
| `mg_dim` | 天空和远处压暗，0–1 |
| `mg_beat` | 灯泡随节拍闪，默认 0，可以跟着音乐打关键帧 |
| `mg_ice` | 冰面配色，默认 3 |

三台相机：`Cam_Front` 正面全景，`Cam_High` 高处俯拍，`Cam_Near` 半身。冰面高度是 0，单位是米，场地中心就是原点。

## 把角色放进场景

1. 打开 `scene/SnowSquare.blend`，选 文件 > 追加，进入 `character/MagicalGirl.blend` 的 `Collection`，追加 `MagicalGirl`。
2. 再追加一次，从 `Action` 里选要用的动作，例如 `MG_Wave`，指定给 `MagicalGirl_Rig`。
3. 第三次追加，从 `Text` 里选 `MG_light_setup.py`，在文本编辑器里打开它，点一次“运行脚本”。这一步把角色的明暗方向接到 `MG_LightDir` 上，不做的话移动它没有反应。
4. 隐藏集合 `Physics` 和物体 `HairPart`；不拿法杖时把 `Wand`、`Tiara` 也隐藏。视口和渲染的开关要一起关。

## 许可

作品按 **[CC BY-NC 4.0](LICENSE)** 发布，并附带一项 **[补充许可](ADDITIONAL_PERMISSIONS.md)**：允许个人创作者拿平台的创作激励和观众的打赏。范围是仓库里的全部内容，包括 Unity 的脚本和着色器。

| 用途                    | 可以吗           |
| --------------------- | ------------- |
| 做视频、图片、直播并公开发布        | 可以，要署名        |
| 上面这些内容拿创作激励、播放分成、观众打赏 | 个人可以          |
| 修改模型和场景，再免费分享         | 可以，要署名并说明改了什么 |
| 出售模型、场景或改编版本          | 不可以           |
| 商单、付费委托、付费才能看的内容      | 需要先联系作者       |
| 商业用途，包括放进收费的游戏、软件或产品  | 需要先联系作者       |


### 署名

发布时写上作者、来源和许可，例如：

> 模型 / 场景：BrumaireParis，来自 <https://github.com/BrumaireParis/magical-girl-snow-square>，CC BY-NC 4.0

## 制作说明

- 角色设定图由 AI 生成。
- 卡通着色参考了 etxp/endfield-rossi-toon（MIT），见 [第三方内容](THIRD_PARTY_NOTICES.md)。
- 广场的气氛参考了 μ's《Snow halation》MV 的圣诞雪夜。布局、模型和贴图都是自己做的，没有使用官方素材，与版权方无关。
- Unity 包个人还没有在 Unity 编辑器里实际导入测试过，仅仅是提供便捷选项，欢迎issue。
