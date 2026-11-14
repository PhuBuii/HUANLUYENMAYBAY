# Báo cáo – Phần mềm Nhận Dạng Máy Bay

---

## SLIDE 1 – Trang bìa

# PHẦN MỀM NHẬN DẠNG MÁY BAY

**Sáng kiến của:**
- Thượng úy Trần Văn Kiệt (70%)
- Trung úy Nguyễn Văn Khương (30%)

**Đơn vị:** Đại đội Thông tin / Phòng Tham mưu / Lữ đoàn 77 / Quân khu 7

**Ngày báo cáo:** 10/05/2026

---

## SLIDE 2 – Tình trạng hiện tại

Hiện nay, huấn luyện nhận dạng máy bay tại đơn vị đang sử dụng hai phương pháp:
- **Mô hình nhôm** – dùng để quan sát hình dạng máy bay
- **Tranh ảnh** – dùng khi thiếu mô hình nhôm

### Những hạn chế còn tồn tại

- Mô hình nhôm **chưa trực quan**, trinh sát viên không quan sát được nhiều góc độ và chưa luyện tập phản xạ nhận biết mục tiêu
- Hình ảnh tĩnh **chưa mô phỏng đầy đủ** hình dáng máy bay như trinh sát viên quan sát ngoài thực tế
- Mô hình nhôm **khó thay đổi chủng loại**, làm giảm chất lượng huấn luyện

---

## SLIDE 3 – Giải pháp đề xuất

### Phần mềm Nhận Dạng Máy Bay

Thay thế tranh ảnh và mô hình nhôm bằng **mô hình 3D trên máy tính**, giúp trinh sát viên:

- Quan sát máy bay từ **nhiều góc độ khác nhau** như thực tế
- **Tương tác trực tiếp**: xoay mô hình, phóng to thu nhỏ
- Làm **bài kiểm tra ngay trên phần mềm** để tự đánh giá mức độ nhận dạng
- Luyện tập **phản xạ nhận biết mục tiêu** thông qua câu hỏi có tính giờ

---

## SLIDE 4 – Cấu trúc phần mềm

Phần mềm gồm **2 phần chính:**

### 1. Tính năng máy bay
Hiển thị mô hình 3D của từng loại máy bay kèm tính năng kỹ chiến thuật.
Trinh sát viên có thể xoay mô hình, phóng to thu nhỏ để quan sát chi tiết từng bộ phận.

### 2. Nhận dạng máy bay
Giao diện luyện tập và kiểm tra gồm hai hình thức:
- **Trắc nghiệm** – Nhìn mô hình, chọn 1 trong 4 đáp án
- **Tên gọi** – Nhìn mô hình, tự gõ tên loại máy bay (không có gợi ý)

Ngoài ra có thêm mục **Thông tin phần mềm:** quốc kỳ các nước, phù hiệu các đơn vị không quân.

---

## SLIDE 5 – Cách sử dụng phần mềm

### Quy trình sử dụng

1. Mở phần mềm → **Đăng nhập** bằng tài khoản đơn vị
2. Vào **màn hình chính** → chọn chức năng muốn sử dụng
3. Chọn **Tính năng máy bay** để học và tìm hiểu trước
4. Chọn **Nhận dạng máy bay** để bắt đầu kiểm tra
5. Xem **bảng điểm chi tiết** sau khi hoàn thành

---

## SLIDE 6 – Tính năng Trắc nghiệm

Giao diện hiển thị **mô hình 3D** của một loại máy bay và **4 đáp án** bên dưới.

**Cách hoạt động:**
- Trinh sát viên quan sát mô hình (có thể xoay để nhìn rõ hơn)
- Chọn đáp án đúng trong vòng **45 giây**
- Phần mềm báo ngay **ĐÚNG** hoặc **SAI** kèm màu sắc
- Tự động chuyển sang câu tiếp theo
- Cuối bài: hiện **bảng điểm từng câu** và **số câu đúng / tổng câu**

**Mỗi vòng thi:** tối đa 10 câu, máy bay xuất hiện ngẫu nhiên

---

## SLIDE 7 – Tính năng Nhập tên

Giao diện hiển thị **mô hình 3D** và một **ô trống** để điền tên.

**Cách hoạt động:**
- Trinh sát viên quan sát mô hình 3D
- Tự gõ tên loại máy bay vào ô trống (không có gợi ý)
- Nhấn Enter để nộp câu trả lời
- Nếu **đúng**: ô nhập chuyển màu xanh
- Nếu **sai hoặc hết giờ**: ô nhập chuyển màu đỏ, hiện đáp án đúng để ghi nhớ

Hình thức này **khó hơn trắc nghiệm**, phù hợp để kiểm tra mức độ ghi nhớ thực sự.

---

## SLIDE 8 – Bảng điểm chi tiết

Sau mỗi bài kiểm tra, phần mềm hiển thị **bảng điểm từng câu:**

| Câu | Đáp án đã chọn/nhập | Kết quả | Thời gian | Điểm |
|---|---|---|---|---|
| 1 | F-16 | Đúng | 3.2 giây | 10 |
| 2 | B-52 | Sai | 12 giây | 0 |
| 3 | MiG-21 | Đúng | 1.8 giây | 10 |
| ... | ... | ... | ... | ... |

Điểm của câu đúng được tính theo tốc độ trả lời trên thang **1-10 điểm**; câu sai hoặc không trả lời được tính **0 điểm**.

Trinh sát viên biết chính xác mình **sai câu nào, loại máy bay nào** cần ôn thêm.

Cuối bảng hiện **tổng kết: số câu đúng / tổng câu** và **xếp hạng sao (0–3 sao).**

---

## SLIDE 9 – So sánh giải pháp cũ và mới

| Nội dung | Giải pháp cũ (tranh ảnh, mô hình nhôm) | Giải pháp mới (phần mềm 3D) |
|---|---|---|
| Tính trực quan | Hình ảnh tĩnh, mô hình cố định, ít góc quan sát | Mô hình 3D động, quan sát được nhiều góc độ |
| Khả năng mô phỏng | Khó mô phỏng hình dạng thực tế | Mô phỏng sát với hình dạng thực tế |
| Tính tương tác | Chủ yếu quan sát, ít tương tác | Xoay mô hình, phóng to thu nhỏ, kiểm tra tự động |
| Điều kiện triển khai | Cần mô hình, vật tư, không gian bảo quản | Chỉ cần máy tính cài phần mềm |
| Khả năng mở rộng | Khó bổ sung loại máy bay mới | Dễ dàng thêm loại máy bay mới |

---

## SLIDE 10 – Mức độ đã triển khai

Phần mềm đã được **thử nghiệm thực tế** tại:
- Đại đội Thông tin – Lữ đoàn 77 – Quân khu 7
- Trung đội TT-QSM trong Lữ đoàn

**Hệ điều hành hỗ trợ:** Windows (32-bit và 64-bit), macOS

**Khả năng mở rộng:** Có thể triển khai tại các đơn vị huấn luyện nhận dạng máy bay trong **toàn quân**

---

## SLIDE 11 – Hiệu quả đạt được

### Hiệu quả quốc phòng – quân sự
Giúp trinh sát viên, cán bộ huấn luyện tổ chức luyện tập có **độ chính xác cao hơn**, linh hoạt hơn. Từ đó nâng cao chất lượng huấn luyện nhận dạng máy bay của trinh sát viên.

### Hiệu quả kinh tế
Phần mềm ổn định, cài đặt một lần dùng lâu dài, **tiết kiệm chi phí** chuẩn bị vật tư huấn luyện so với mua và bảo quản mô hình nhôm.

### Chi phí sản xuất
**1.500.000 VNĐ** (bản quyền phần mềm Unity Pro)

---

## SLIDE 12 – Kết luận

Phần mềm Nhận Dạng Máy Bay là giải pháp **ứng dụng công nghệ thông tin vào huấn luyện quân sự**, giúp:

- Trinh sát viên luyện tập nhận dạng máy bay **trực quan, sát thực tế** hơn so với tranh ảnh và mô hình nhôm
- Kiểm tra được **phản xạ và tốc độ nhận biết** mục tiêu
- Triển khai **thuận tiện, tiết kiệm**, không cần vật tư hay không gian bảo quản

Phần mềm có thể **mở rộng áp dụng trong toàn quân** tại các đơn vị có nhu cầu huấn luyện nhận dạng máy bay.
