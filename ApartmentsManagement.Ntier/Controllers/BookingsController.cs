using BusinessLogicLayer;
using CommonDataLayer.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace ApartmentsManagement.Ntier.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BookingsController : BasesController<Booking>
    {
        private readonly IBookingBL _bookingBL;
        private readonly IResidentBL _residentBL;
        private readonly IHubContext<NotificationHub> _hubContext;

        public BookingsController(
            IBookingBL bookingBL,
            IResidentBL residentBL,
            IHubContext<NotificationHub> hubContext) : base(bookingBL)
        {
            _bookingBL = bookingBL;
            _residentBL = residentBL;
            _hubContext = hubContext;
        }

        public override IActionResult Update(Guid id, Booking data)
        {
            var result = base.Update(id, data);
            if (result is ObjectResult { StatusCode: >= 400 })
                return result;

            try
            {
                var booking = _bookingBL.GetById(id);
                var resident = booking == null
                    ? null
                    : _residentBL.GetById(booking.ResidentId);

                if (booking != null && resident != null)
                {
                    // Chỉ phát sự kiện sau khi Booking và Payment đã lưu thành công.
                    // Mỗi app nhận tín hiệu rồi tự tải dữ liệu thuộc tài khoản của mình.
                    _hubContext.Clients.All
                        .SendAsync(
                            "BookingUpdated",
                            booking.BookingId,
                            booking.Status)
                        .GetAwaiter()
                        .GetResult();
                }
            }
            catch (Exception ex)
            {
                // Mất SignalR không được làm thao tác duyệt Booking thất bại.
                Console.WriteLine($"Cannot send BookingUpdated: {ex.Message}");
            }

            return result;
        }
    }
}
