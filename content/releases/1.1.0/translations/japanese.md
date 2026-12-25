<!-- English text 6238207ae745. Warning: 注意 -->
*英語から翻訳した文章です。わかりにくい箇所があれば、[英語版](https://umanamente.github.io/rfe/releases/1.1.0/)をご覧ください。*

RimFactory Evolved 1.1.0

## アームは在庫を維持、ベルトは壁越え、倉庫は待機

アームで機械の在庫を一定に保てるようになり、完成した拠点にもベルトを通せるようになりました。倉庫を解体しても、初期設定では中身が消えなくなりました。

> [!WARNING]
> コロニーの屠畜ルールでは、訓練済みの動物は保護されません。屠畜場でこのルールを有効にする前に、上限を確認してください。

### 主な変更点

**機械のそばに在庫を**\
![機械のそばに在庫を](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
搬送アーム（transfer arm）が、出力先のアイテムをそれぞれ指定した数まで補充し、そこで止まるようになりました。たとえば、機械のそばに材料を常に20個置いておけます。「Arm settings」で「Keep stocked」を選んでください。指定した数ずつ運ばせたいときは「Batches」を選びます。 [インタラクティブデモ](https://umanamente.github.io/rfe/guide/pullers/) · [開発の裏側](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**障害物を越えるベルト**\
![障害物を越えるベルト](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
壁の中を通したり、機械や別のベルトの下をくぐらせたりして、空いているマスまでベルトをドラッグできます。壁内ベルト（wall belt）や地下ベルト（underground belt）は自動で計画されます。天然の岩は先に採掘してください。地下ベルトの先に続くラインは、電力につないでください。 [インタラクティブデモ](https://umanamente.github.io/rfe/guide/belts/) · [開発の裏側](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**選択を待つ倉庫**\
倉庫の解体、梱包、移動は、倉庫が空になるまで待つようになりました。倉庫の上に出る一時停止マークにカーソルを合わせると、そのまま待つか、中身を周囲に出すか、破棄するかを選べます。 [続きを読む](https://umanamente.github.io/rfe/devices/storage/) · [開発の裏側](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### その他の新要素

- **冷蔵デジタル倉庫**（refrigerated digital storage unit）と冷蔵入出力ポート（fridge I/O port）は、冷蔵庫MODがなくても中のアイテムを冷やすようになりました。 [続きを読む](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **コンベアベルト**（conveyor belt）は、「Batch」を使うと、指定した数になるか、スタックが満杯になるまでアイテムをためてから流せます。初期設定では、指定した数や満杯に達していなくても、新しいアイテムが10秒間来なければ流れます。

- **屠畜場**（slaughterhouse）に、飼っている動物の数が表示されるようになりました。コロニーの自動屠畜の上限に従わせることもできます。「Slaughter」で選んでください。 [インタラクティブデモ](https://umanamente.github.io/rfe/guide/slaughter/)

- **建設クーリエと建設キャラバン**（construction courier、construction caravan）が、アーカイブ倉庫（archival storage unit）から資材を取り出せるようになりました。「Links」で接続してください。 [続きを読む](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **ベルト上とアーカイブ倉庫内のアイテム**も、資源一覧に数えられるようになりました。「在庫 X 個まで繰り返す」の加工でも、ベルト上の分を数えます。アーカイブ倉庫内のアイテムを入植者が使うには、これまでどおりポートが必要です。

- **ドリル**から新しく出た塊を、運搬対象に指定できるようになりました。オーガドリル（auger drill）、パルスドリル Mk.I（pulse drill Mk.I）、プラズマドリル（plasma drill）で「Haul chunks」をオンにしてください。

- **Vanilla Nutrient Paste Expanded のペーストグラインダー**が、スマートホッパー（smart hopper）と、出力モードの入出力ポート（I/O port）から食料を取り込むようになりました。

### 修正

- **グラヴシップ**の飛行中にセーブし、そのデータをロードして着陸しても、倉庫と積荷が失われなくなりました。

- **入植者**が、たどり着けない高性能入出力ポート（advanced I/O port）に食事が置かれたせいで、空腹のままになることがなくなりました。 [開発の裏側](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **ポート**のリンクは、接続先の倉庫が別のマップにある間も維持されるようになりました。 [開発の裏側](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **加工**では、「Toggle the Advanced IO CanReach Patch」をオンにすると、壁で隔てられた倉庫の中身も高性能入出力ポート経由で使えます。初期設定ではオフです。

- **目標数を決めた加工**で、組立機の中にある完成品が二重に数えられなくなりました。

- **アーカイブ倉庫**は、電力があるときだけ搬入と取引ができるようになりました。搬入には、空き容量があり、入植者がたどり着けることも必要です。

- **シルバー**は、電力の通った倉庫にある分もサービスの支払いに使われるようになりました。

- **出力ポート**から、デジタル倉庫（digital storage unit）にある梱包済みの建物を取り出せるようになりました。

- **ドローン**は、作業を割り当てていたMODを外した後も、また働けるようになりました。運んでいるアイテムは、そのまま持ち続けます。

- **大きなアーカイブ倉庫**があっても、ゲームが重くなりにくくなりました。すべてのスタックを常にチェックすることはなくなりました。 [開発の裏側](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### 知っておきたいこと

- **上限を設定し、ゾーンを指定していないアームや機械**は、これまでより早く止まることがあります。ベルト上とアーカイブ倉庫内のアイテムも数えるようになったためです。この数え方はMOD設定でオフにできます。 [続きを読む](https://umanamente.github.io/rfe/help/mod-settings/)

- 選択を省きたいときは、MOD設定で「Unload storage units before deconstruction」をオンにしてください。アイテムを残すための以前の設定は、これに置き換わりました。

- 搬送アームの「Extraction」ボタンは「Arm settings」に変わりました。以前のセーブデータにあるアームは、選んだ内容をそのまま引き継ぎます。
