using BusinessLogicLayer;
using CommonDataLayer.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace ApartmentsManagement.Ntier.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ContractsController : BasesController<Contract>
    {
        private readonly IContractBL _contractBL;
        private readonly IResidentBL _residentBL;
        private readonly IHubContext<NotificationHub> _hubContext;

        public ContractsController(
            IContractBL contractBL,
            IResidentBL residentBL,
            IHubContext<NotificationHub> hubContext) : base(contractBL)
        {
            _contractBL = contractBL;
            _residentBL = residentBL;
            _hubContext = hubContext;
        }

        [Authorize]
        [HttpPost("addResidentToContract")]
        public async Task<IActionResult> AddResidentToContract([FromBody] ContractResident contractResident)
        {
            try
            {
                // Thêm mới hoặc khôi phục liên kết đã xóa mềm để không bị
                // lỗi trùng khóa kép ContractId và ResidentId.
                Guid result = await _contractBL
                    .AddOrRestoreResidentToContract(contractResident);
                await NotifyApartmentChanged(contractResident);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [Authorize]
        [HttpPost("updateResidentToContract")]
        public async Task<IActionResult> UpdateResidentToContract(
            [FromBody] ContractResident contractResident)
        {
            try
            {
                Guid result = await _contractBL
                    .UpdateResidentToContract(contractResident);
                await NotifyApartmentChanged(contractResident);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        private async Task NotifyApartmentChanged(
            ContractResident contractResident)
        {
            try
            {
                var resident = _residentBL.GetById(contractResident.ResidentId);
                if (resident == null) return;

                await _hubContext.Clients
                    .User(resident.AccountId.ToString())
                    .SendAsync("ApartmentUpdated", contractResident.ContractId);
            }
            catch (Exception ex)
            {
                // Client offline không được làm thay đổi hợp đồng thất bại.
                Console.WriteLine($"Cannot send ApartmentUpdated: {ex.Message}");
            }
        }
    }
}
