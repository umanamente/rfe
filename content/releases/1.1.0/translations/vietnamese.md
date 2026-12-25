<!-- English text 6238207ae745. Warning: Cảnh báo -->
*Dịch từ tiếng Anh. Nếu có chỗ nào chưa rõ, hãy xem [bản tiếng Anh](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Tay chuyển hàng giữ đủ hàng, băng chuyền xuyên tường, kho chờ bạn chọn

Tay chuyển hàng có thể giữ cho máy luôn đủ hàng, còn băng chuyền có thể đi xuyên qua căn cứ đã xây xong. Theo mặc định, tháo dỡ kho chứa không còn phá hủy đồ bên trong.

> [!WARNING]
> Quy tắc giết mổ của thuộc địa không bảo vệ động vật đã huấn luyện. Hãy kiểm tra các giới hạn trước khi bật quy tắc này cho lò mổ.

### Nổi bật

**Luôn có sẵn hàng cạnh máy**\
![Luôn có sẵn hàng cạnh máy](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Với từng loại vật phẩm, tay chuyển hàng (transfer arm) có thể bù hàng ở đầu ra cho đủ số lượng bạn chọn rồi dừng. Ví dụ, nó giữ sẵn 20 nguyên liệu cùng loại cạnh máy. Chọn "Keep stocked" trong "Arm settings", hoặc "Batches" để mỗi lần chuyển một số lượng đã chọn. [Bản demo tương tác](https://umanamente.github.io/rfe/guide/pullers/) · [Hậu trường](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Băng chuyền vượt vật cản**\
![Băng chuyền vượt vật cản](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Kéo băng chuyền (conveyor belt) xuyên qua tường, hoặc bên dưới máy hay băng chuyền khác, đến một ô trống. Game sẽ tự đặt bản thiết kế băng chuyền trong tường (wall belt) hoặc băng chuyền ngầm (underground belt). Nếu vướng đá tự nhiên thì hãy đào trước, và nhớ nối điện cho đoạn băng chuyền phía sau đoạn ngầm. [Bản demo tương tác](https://umanamente.github.io/rfe/guide/belts/) · [Hậu trường](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Kho chờ bạn chọn**\
Lệnh tháo dỡ, đóng gói hoặc di chuyển kho chứa giờ sẽ chờ đến khi kho trống. Trỏ chuột vào biểu tượng tạm dừng phía trên kho để chọn chờ tiếp, dỡ đồ ra xung quanh hoặc hủy đồ. [Đọc thêm](https://umanamente.github.io/rfe/devices/storage/) · [Hậu trường](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Điểm mới khác

- **Kho lạnh kỹ thuật số** (refrigerated digital storage unit) và cổng vào/ra giữ lạnh (fridge I/O port) giờ tự làm lạnh đồ mà không cần mod tủ lạnh. [Đọc thêm](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Băng chuyền** có thể gom đủ số lượng đã chọn hoặc đủ một chồng nhờ "Batch". Theo mặc định, chồng chưa đủ sẽ được chuyển đi nếu 10 giây không có thêm đồ mới.

- **Lò mổ** (slaughterhouse) hiển thị số động vật bạn đang có và có thể theo giới hạn giết mổ tự động của thuộc địa. Chọn trong "Slaughter". [Bản demo tương tác](https://umanamente.github.io/rfe/guide/slaughter/)

- **Xe xây dựng cỡ vừa (construction courier) và cỡ lớn (construction caravan)** có thể lấy vật liệu từ kho kỹ thuật số siêu lớn (archival storage unit). Kết nối kho trong "Links". [Đọc thêm](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Đồ trên băng chuyền và trong kho kỹ thuật số siêu lớn** giờ được tính vào danh sách tài nguyên. Công việc "làm đến khi đủ X lần" cũng tính cả đồ trên băng chuyền. Cư dân vẫn cần một cổng vào/ra (I/O port) để lấy đồ trong kho siêu lớn.

- **Máy khoan** có thể đánh dấu các tảng đá và tảng xỉ thép mới để vận chuyển. Bật "Haul chunks" trên khoan xoắn (auger drill), khoan xung Mk.I (pulse drill Mk.I) hoặc khoan plasma (plasma drill).

- **Máy nghiền (paste grinder)** của Vanilla Nutrient Paste Expanded lấy được thức ăn từ phễu thông minh (smart hopper) và từ cổng vào/ra ở chế độ xuất.

### Đã sửa

- **Phi thuyền trọng trường** giữ nguyên kho chứa và hàng hóa khi bạn lưu game lúc đang bay, tải lại rồi hạ cánh.

- **Cư dân** không còn phải nhịn đói chỉ vì bữa ăn của họ nằm ở một cổng vào/ra nâng cao mà họ không đến được. [Hậu trường](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Cổng vào/ra** vẫn giữ liên kết khi kho chứa của chúng ở bản đồ khác. [Hậu trường](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Công việc** có thể dùng kho chứa bị tường vây kín thông qua cổng vào/ra nâng cao (advanced I/O port) khi bật "Toggle the Advanced IO CanReach Patch". Tùy chọn này mặc định tắt.

- **Công việc có số lượng mục tiêu** không còn đếm hai lần các sản phẩm bên trong máy lắp ráp.

- **Kho kỹ thuật số siêu lớn** chỉ nhận hàng và giao dịch khi có điện. Muốn nhận hàng, kho còn phải có chỗ trống và cư dân phải đến được kho.

- **Bạc** trong kho chứa có điện giờ dùng được để trả phí dịch vụ.

- **Cổng vào/ra ở chế độ xuất** giờ lấy được các công trình đã đóng gói ra từ kho kỹ thuật số.

- **Drone** hoạt động trở lại sau khi bạn gỡ một mod từng giao việc cho chúng. Chúng vẫn giữ đồ đang mang.

- **Kho kỹ thuật số siêu lớn chứa nhiều đồ** giờ ít làm chậm game hơn. Game không còn liên tục kiểm tra từng chồng đồ. [Hậu trường](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Nên biết

- **Tay chuyển hàng và máy có đặt giới hạn** nhưng không chọn khu vực có thể dừng sớm hơn, vì đồ trên băng chuyền và trong kho kỹ thuật số siêu lớn giờ cũng được tính. Bạn có thể tắt điều này trong cài đặt mod. [Đọc thêm](https://umanamente.github.io/rfe/help/mod-settings/)

- Bật "Unload storage units before deconstruction" trong cài đặt mod để bỏ qua bước chọn. Tùy chọn này thay cho tùy chọn cũ dùng để giữ lại đồ.

- Nút "Extraction" trên tay chuyển hàng giờ có tên là "Arm settings". Tay chuyển hàng trong các bản lưu cũ vẫn giữ nguyên lựa chọn.
