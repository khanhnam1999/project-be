using BusinessLogicLayer;
using CommonDataLayer.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace ApartmentsManagement.Ntier.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class IncidentsController : BasesController<Incident>
    {
        private readonly IIncidentBL _incidentBL;
        private readonly IHubContext<NotificationHub> _hubContext;

        public IncidentsController(
            IIncidentBL incidentBL,
            IHubContext<NotificationHub> hubContext) : base(incidentBL)
        {
            _incidentBL = incidentBL;
            _hubContext = hubContext;
        }

        public override IActionResult Update(Guid id, Incident data)
        {
            var result = base.Update(id, data);
            if (result is ObjectResult { StatusCode: >= 400 })
                return result;

            try
            {
                // App sẽ tự tải dữ liệu theo token sau khi nhận mã và trạng thái mới.
                _hubContext.Clients.All
                    .SendAsync("IncidentUpdated", id, data.Status)
                    .GetAwaiter()
                    .GetResult();
            }
            catch (Exception ex)
            {
                // Lỗi realtime không được làm thao tác cập nhật sự cố thất bại.
                Console.WriteLine($"Cannot send IncidentUpdated: {ex.Message}");
            }

            return result;
        }
    }
}
