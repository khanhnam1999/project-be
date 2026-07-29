using CommonDataLayer.DTO;
using CommonDataLayer.Entities;
using CommonDataLayer.Enum;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccessLayer
{
    public class ApartmentDL : BaseDL<Apartment>, IApartmentDL
    {
        private readonly DbSet<Apartment> _dbSet;
        private readonly DbSet<Contract> _dbSetContract;
        private readonly CondoContext _condoContext;
        public ApartmentDL(CondoContext condoContext) : base(condoContext)
        {
            _condoContext = condoContext;
            _dbSet = condoContext.Set<Apartment>();
            _dbSetContract = condoContext.Set<Contract>();
        }

        public override FilterResult<Apartment> FilterData(FilterData filterData)
        {
            SynchronizeOccupancyStatuses();
            return base.FilterData(filterData);
        }

        public override Apartment GetById(Guid id)
        {
            SynchronizeOccupancyStatuses(id);
            var query = _dbSet.Where(NotDeleted<Apartment>())
               .Include(x => x.Contracts.Where(a => !a.IsDeleted))
                    .ThenInclude(c => c.ContractResidents.Where(cr => !cr.IsDeleted))
               .Include(x => x.Incidents.Where(a => !a.IsDeleted));

            return query.FirstOrDefault(x => x.ApartmentId == id);
        }

        public async Task<ApartmentReportDto> GetApartmentReport()
        {
            SynchronizeOccupancyStatuses();
            ApartmentReportDto results = new ApartmentReportDto();

            results.EmptyCount = await _dbSet.CountAsync(a => !a.IsDeleted && a.Status == ApartmentStatusEnum.Available);
            results.MaintenanceCount = await _dbSet.CountAsync(a => !a.IsDeleted && a.Status == ApartmentStatusEnum.Maintenance);
            results.OwnedCount = await _dbSetContract.CountAsync(a => !a.IsDeleted && a.Type == ContractTypeEnum.Cash);
            results.RentedCount = await _dbSetContract.CountAsync(a => !a.IsDeleted && a.Type == ContractTypeEnum.Rental);
            results.TotalCount = await _dbSet.CountAsync(a => !a.IsDeleted);

            return results;
        }

        private void SynchronizeOccupancyStatuses(Guid? apartmentId = null)
        {
            var apartments = _dbSet.Where(a =>
                !a.IsDeleted
                && (!apartmentId.HasValue
                    || a.ApartmentId == apartmentId.Value)
                && (a.Status == ApartmentStatusEnum.Available
                    || a.Status == ApartmentStatusEnum.Occupied))
                .ToList();
            bool hasChanges = false;

            foreach (Apartment apartment in apartments)
            {
                var activeContracts = _dbSetContract.Where(contract =>
                    !contract.IsDeleted
                    && contract.ApartmentId == apartment.ApartmentId);
                var staleContracts = activeContracts.Where(contract =>
                    contract.ContractResidents.Any()
                    && !contract.ContractResidents.Any(resident =>
                        !resident.IsDeleted))
                    .ToList();

                foreach (Contract contract in staleContracts)
                {
                    contract.IsDeleted = true;
                    contract.ModifiedDate = DateTime.Now;
                    hasChanges = true;
                }

                bool hasActiveResidents = activeContracts.Any(contract =>
                    contract.ContractResidents.Any(resident =>
                        !resident.IsDeleted));
                ApartmentStatusEnum expectedStatus = hasActiveResidents
                    ? ApartmentStatusEnum.Occupied
                    : ApartmentStatusEnum.Available;

                if (apartment.Status == expectedStatus) continue;

                apartment.Status = expectedStatus;
                apartment.ModifiedDate = DateTime.Now;
                hasChanges = true;
            }

            if (hasChanges)
            {
                _condoContext.SaveChanges();
            }
        }
    }
}
