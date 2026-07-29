using CommonDataLayer.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccessLayer
{
    public interface IContractDL : IBaseDL<Contract>
    {
        Task<Guid> AddOrRestoreResidentToContract(
            ContractResident contractResident);

        Task<Guid> UpdateResidentToContract(ContractResident contractResident);

        Task<List<Contract>> GetListContractsWithoutCashType();
    }
}
