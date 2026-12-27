<!-- English text 25ed8a29c05f. Warning:  -->
*Dịch từ tiếng Anh. Nếu có chỗ nào chưa rõ, hãy xem [bản tiếng Anh](https://umanamente.github.io/rfe/releases/1.3.0/).*

RimFactory Evolved 1.3.0

## Xe chạy điện và drone dọn mặt bằng xây dựng

Xe xây dựng cỡ vừa và cỡ lớn giờ sạc được từ dây điện, cả khi đỗ lẫn khi đang chạy. Khi xe đỗ, drone của xe sẽ chặt những cây vướng bản thiết kế của bạn.

### Điểm nổi bật

**Xe chạy bằng điện**\
![Xe chạy bằng điện](https://umanamente.github.io/rfe/releases/1.3.0/charging.jpg)\
Xe xây dựng cỡ vừa (construction courier) và cỡ lớn (construction caravan) giờ có pin, sạc từ dây điện trong phạm vi 6 ô, dù đang đỗ hay đang chạy. Xe chỉ dùng nhiên liệu khi hết pin. Lúc pin yếu, xe sẽ chạy men theo dây điện hoặc dừng cạnh dây để sạc. [Đọc thêm](https://umanamente.github.io/rfe/devices/logistics/wagons/)

**Drone dọn mặt bằng**\
![Drone dọn mặt bằng](https://umanamente.github.io/rfe/releases/1.3.0/trees.jpg)\
Khi xe đỗ, drone của xe chặt cây nằm trên bản thiết kế, dời gỗ và các vật phẩm khác sang một bên, rồi giao vật liệu. Nếu xe có hai hoặc ba drone, một chiếc luôn rảnh để giao hàng. Xe cần có nâng cấp “Drone bay”.

**Tất cả xe trong một cửa sổ**\
![Tất cả xe trong một cửa sổ](https://umanamente.github.io/rfe/releases/1.3.0/wagons.jpg)\
Chọn “Wagon window” trên một xe để xem pin, nâng cấp, thiết lập và lý do xe đang chờ. “All wagons” hiện danh sách xe và bản đồ nhỏ của thuộc địa. Bạn cũng có thể mở phần này bằng nút hình máy trộn bê tông ở thanh dưới cùng màn hình.

### Điểm mới khác

- **Xe xây dựng cỡ vừa và cỡ lớn** có hai nâng cấp mới. “Battery” trữ được nhiều điện hơn và sạc được từ dây điện cách xe tối đa 12 ô. “Power link” sạc cho xe qua các kho đã liên kết, xa bao nhiêu cũng được.

- **Máy tiếp nhiên liệu (fueling dispenser)** nạp loại đạn bạn đã chọn cho ụ súng, súng cối và máy nạp đạn tự động của Combat Extended. Nếu bạn chọn loại khác, máy sẽ tháo đạn cũ ra. [Đọc thêm](https://umanamente.github.io/rfe/help/compatibility/)

- **Máy tái chế thông minh (smart recycler)** không đụng đến đạn của Combat Extended, còn drone tuân theo quy tắc về giáp và cận chiến của mod đó.

- **Xe thiếu năng lượng** cho chuyến đi vẫn giữ lệnh của bạn. Khi đã sạc điện hoặc tiếp nhiên liệu xong, xe sẽ tự lên đường.

- **Xe đang chạy** vẫn nhận thiết lập mới và thêm được nâng cấp vào hàng chờ. Bạn cũng có thể bỏ một nâng cấp khỏi hàng chờ mà vẫn giữ các nâng cấp còn lại.

- **Dây điện** sáng lên khi đang sạc cho xe. Nếu đoạn dây gần nhất nằm ngoài tầm sạc một chút, các vạch đứt màu đỏ sẽ hiện ra.

- **Mỗi xe** đều có tên và số, ví dụ “Courier 2”. Muốn đổi tên, hãy bấm vào hình cây bút chì trong cửa sổ của xe.

### Đã sửa

- **Súng cối** giờ nhận được đạn từ máy tiếp nhiên liệu ngay cả khi có cư dân đang điều khiển. Không có Combat Extended thì vẫn hoạt động như vậy.

- **Drone** không còn kích hoạt bẫy nữa mà bay qua phía trên.

### Nên biết

- **Xe xây dựng cỡ vừa và cỡ lớn** khi ở gần dây điện sẽ lấy tối đa 10.000 W cho đến khi đầy pin. Xe có thể rút ắc quy của thuộc địa xuống còn 20%, sau đó chỉ lấy phần điện dư.

- **Giao hàng không dây và drone** của xe xây dựng cỡ vừa và cỡ lớn sẽ tạm ngưng khi pin và nhiên liệu của xe sắp cạn. Phần còn lại được để dành cho việc di chuyển.

- **Các thẻ cũ của xe**, như “Supplies” và “Links”, không còn nữa. Các thiết lập đó giờ nằm trong “Wagon window”. Bạn có thể tìm “Wireless delivery” trong mục “More settings”.

- **Tell the Modder** là một mod khác dùng để báo lỗi. Nếu bật cả hai mod, bạn sẽ chỉ thấy biểu tượng con bọ của Tell the Modder. Khi ấy, nút “Report a problem” trong phần thiết lập mod sẽ bị ẩn.
