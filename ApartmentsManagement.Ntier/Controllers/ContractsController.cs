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
        private readonly IBaseBL<ContractResident> _contractResidentBL;
        public ContractsController(IContractBL contractBL, IBaseBL<ContractResident> contractResidentBL) : base(contractBL)
        {
            _contractBL = contractBL;
            _contractResidentBL = contractResidentBL;
        }

        [Authorize]
        [HttpPost("addResidentToContract")]
        public async Task<IActionResult> AddResidentToContract([FromBody] ContractResident contractResident)
        {
            try
            {
                Guid result = await _contractResidentBL.Add(contractResident);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [Authorize]
        [HttpPost("updateResidentToContract")]
        public IActionResult UpdateResidentToContract([FromBody] ContractResident contractResident)
        {
            try
            {
                Guid result = _contractBL.UpdateResidentToContract(contractResident);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
    }
}
