<!-- English text 6238207ae745. Warning: 警告 -->
*本文譯自英文。如有不清楚的地方，請參閱[英文版](https://umanamente.github.io/rfe/releases/1.1.0/)。*

RimFactory Evolved 1.1.0

## 提取器保持庫存，輸送帶穿牆，儲存單元等你決定

提取器可以替機器保持庫存，輸送帶可以穿過已經蓋好的基地。拆除儲存單元時，預設不再銷毀裡面的物品。

> [!WARNING]
> 殖民地的屠宰規則不會保護受過訓練的動物。在屠宰場啟用這些規則之前，請先檢查數量上限。

### 重點

**機器旁的庫存**\
![機器旁的庫存](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
提取器可以把輸出格的每種物品補到指定數量，然後停下。例如，讓機器旁隨時備有 20 個某種原料。在「提取器設定」中選擇「保持庫存」即可。如果想每次搬運指定數量，就選「分批搬運」。 [互動展示](https://umanamente.github.io/rfe/guide/pullers/) · [幕後故事](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**輸送帶穿越障礙**\
![輸送帶穿越障礙](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
拖曳輸送帶穿過牆壁，或從機器或其他輸送帶底下穿過，拉到空格就行。遊戲會規劃好牆內輸送帶或地下輸送帶。遇到天然岩石要先挖開，地下輸送帶後面的線路也要接上電力。 [互動展示](https://umanamente.github.io/rfe/guide/belts/) · [幕後故事](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**儲存單元等你決定**\
拆除、打包或移動儲存單元時，現在會等到它清空才進行。把滑鼠移到它上方的暫停標誌，就能選擇繼續等待、把物品卸到周圍，或是銷毀物品。 [閱讀更多](https://umanamente.github.io/rfe/devices/storage/) · [幕後故事](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### 其他新增內容

- **冷藏數位儲存單元**和冷藏 I/O 連接埠現在不需要冰箱模組，也能冷藏裡面的物品。 [閱讀更多](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **輸送帶**可以用「批次」集齊指定數量或集滿一堆再送出。預設情況下，沒集滿的物品堆如果 10 秒內沒有新物品加入，也會送出。

- **屠宰場**會顯示你有多少動物，也可以依照殖民地的自動屠宰上限運作。在「屠宰」中選擇。 [互動展示](https://umanamente.github.io/rfe/guide/slaughter/)

- **施工運輸車（信使）和施工運輸車（長途）** 可以從封存儲存單元取用材料。在「連接」中連上即可。 [閱讀更多](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **輸送帶上和封存儲存單元裡的物品**現在會計入資源清單。「製作直到擁有x個」的選單也會計算輸送帶上的物品。殖民者仍然需要連接埠才能取用封存的物品。

- **鑽機**可以把新產生的石塊標記為待搬運。在螺旋鑽機、脈衝鑽機 Mk.I 或電漿鑽機上開啟「運送石塊」即可。

- **營養膏研磨機**（來自 Vanilla Nutrient Paste Expanded）可以從智慧進料口取用食物，也可以從輸出模式的 I/O 連接埠取用。

### 修正

- **重力船**在飛行途中存檔，讀檔後再降落，儲存單元和貨物都會保留。

- **殖民者**不會再因為餐點放在他們到不了的進階 I/O 連接埠而挨餓。 [幕後故事](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **連接埠**在儲存單元位於另一張地圖時，仍會保留連接。 [幕後故事](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **選單**可以透過進階 I/O 連接埠使用被牆隔開的儲存單元，但要先開啟「進階 I/O 連接埠的可達性補丁」。這個選項預設關閉。

- **有目標數量的選單**不會再把通用工作站裡的產品算兩次。

- **封存儲存單元**只有在通電時才能收貨和交易。收貨還需要有空間，而且殖民者能夠到達。

- **白銀**放在通電的儲存單元裡，現在可以用來支付服務費用。

- **輸出連接埠**現在會送出數位儲存單元裡已打包的建築。

- **無人機**不會再因為你移除了曾指派工作給它們的模組而停擺，攜帶的物品也會保留。

- **存量龐大的封存儲存單元**對遊戲速度的影響變小了。遊戲不再一直檢查每一堆物品。 [幕後故事](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### 小提醒

- **設了上限但沒有指定儲存區的提取器和機器**可能會更早停下，因為輸送帶上和封存儲存單元裡的物品現在也會計入。可以在模組設定中關閉這種計算方式。 [閱讀更多](https://umanamente.github.io/rfe/help/mod-settings/)

- 在模組設定中開啟「拆除前先清空儲存單元」，就能跳過這個選擇。它取代了原本保留物品的選項。

- 提取器上的「提取」按鈕現在改為「提取器設定」。舊存檔中的提取器會保留原本的選擇。
