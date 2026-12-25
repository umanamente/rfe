<!-- English text 6238207ae745. Warning: 警告 -->
*本文由英文翻译而来。如有不清楚的地方，请查看[英文版](https://umanamente.github.io/rfe/releases/1.1.0/)。*

RimFactory Evolved 1.1.0

## 提取器保持库存，传送带穿墙，存储单元等你决定

提取器可以让机器旁一直有库存，传送带可以穿过已经建好的基地。拆除存储单元时，默认不再销毁里面的物品。

> [!WARNING]
> 殖民地的自动屠宰规则不会保护受过训练的动物。在屠宰场启用这些规则之前，请先检查上限。

### 重点更新

**机器旁常备库存**\
![机器旁常备库存](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
物品提取器可以把输出格的每种物品补到指定数量，然后停下。比如，让机器旁保持 20 个某种原料。在“提取器设置”里选择“保持库存”即可。如果想每次搬运指定数量，就选“分批搬运”。 [互动演示](https://umanamente.github.io/rfe/guide/pullers/) · [幕后故事](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**传送带穿过障碍**\
![传送带穿过障碍](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
拖动铺设传送带时，可以直接穿过墙壁，也可以从机器或其他传送带下方穿过，拖到空格子就行。游戏会自动规划壁内传送带或地下传送带。天然岩石要先挖开，地下传送带后面的线路要接上电力。 [互动演示](https://umanamente.github.io/rfe/guide/belts/) · [幕后故事](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**存储单元等你决定**\
拆除、打包或移动存储单元时，现在会等到它清空再进行。把鼠标移到它上方的暂停标志上，可以选择继续等待、把物品卸到周围，或者销毁物品。 [查看详情](https://umanamente.github.io/rfe/devices/storage/) · [幕后故事](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### 其他新增

- **冷藏数字存储单元**和冷藏 I/O 端口现在不需要冰箱模组也能冷藏物品。 [查看详情](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **传送带**可以通过“批次”集齐指定数量或集满一堆再送出。默认情况下，如果 10 秒内没有新物品，没集满的物品堆也会送出。

- **屠宰场**会显示你有多少动物，也可以按照殖民地的自动屠宰上限来屠宰。在“屠宰”里选择。 [互动演示](https://umanamente.github.io/rfe/guide/slaughter/)

- **两种施工运输车（信使和长途）** 都可以从归档存储单元取用材料。在“连接”里连上即可。 [查看详情](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **传送带上和归档存储单元里的物品**现在会计入资源列表。“维持 X 个”清单也会统计传送带上的物品。殖民者要取用归档存储单元里的物品，仍然需要端口。

- **钻机**可以把新产出的石块标记为待搬运。在螺旋钻机、脉冲钻机 Mk.I 或等离子钻机上开启“搬运石块”即可。

- **营养膏研磨机**（来自 Vanilla Nutrient Paste Expanded）现在可以从智能进料口和输出模式的 I/O 端口取用食物。

### 修复

- **逆重飞船**飞行途中存档，读档后再降落，船上的存储单元和货物现在都会保留。

- **殖民者**不会再因为餐食放在自己到不了的高级 I/O 端口而挨饿。 [幕后故事](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **端口**所连的存储单元在其他地图上时，连接也会保留。 [幕后故事](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **清单**现在可以通过高级 I/O 端口使用被墙封住的存储单元。这需要开启“高级 I/O 端口的可达性补丁”，该选项默认关闭。

- **有目标数量的清单**不再重复计算通用工作站里的产品。

- **归档存储单元**只有在通电时才能接收物品和进行交易。接收物品还需要有空位，并且殖民者能够到达。

- **白银**放在通电的存储单元里，现在也能用来支付服务费用。

- **输出端口**现在可以送出数字存储单元里已打包的建筑。

- **无人机**领了某个模组的工作后，就算你移除这个模组，它们现在也能重新开始工作，携带的物品也会保留。

- **存放大量物品的归档存储单元**对游戏速度的影响变小了。游戏不会再一直检查每一堆物品。 [幕后故事](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### 小提示

- **设了上限的提取器和机器**如果没有指定储存区，可能会更早停下，因为传送带上和归档存储单元里的物品现在也会计入。可以在模组设置里关闭这项统计。 [查看详情](https://umanamente.github.io/rfe/help/mod-settings/)

- 如果不想每次都做选择，可以在模组设置里开启“拆除前先清空存储单元”。它取代了原来的保留物品选项。

- 物品提取器上的“提取”按钮现在叫“提取器设置”。旧存档里的提取器会保留原来的选择。
