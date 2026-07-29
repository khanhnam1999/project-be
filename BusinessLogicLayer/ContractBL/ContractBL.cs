using CommonDataLayer.Entities;
using DataAccessLayer;

namespace BusinessLogicLayer
{
    public class ContractBL : BaseBL<Contract>, IContractBL
    {
        private IContractDL _contracDL;
        public ContractBL(IContractDL contracDL) : base(contracDL)
        {
            _contracDL = contracDL;
        }

        public async Task<Guid> AddOrRestoreResidentToContract(
            ContractResident contractResident)
        {
            return await _contracDL
                .AddOrRestoreResidentToContract(contractResident);
        }

        public async Task<Guid> UpdateResidentToContract(
            ContractResident contractResident)
        {
            return await _contracDL.UpdateResidentToContract(contractResident);
        }
    }
}
