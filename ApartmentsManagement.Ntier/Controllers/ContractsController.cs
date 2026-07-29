using BusinessLogicLayer;
using CommonDataLayer.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApartmentsManagement.Ntier.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ContractsController : BasesController<Contract>
    {
        private readonly IContractBL _contractBL;
        public ContractsController(IContractBL contractBL) : base(contractBL)
        {
            _contractBL = contractBL;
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
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
    }
}
