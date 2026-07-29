using CommonDataLayer.DTO;
using CommonDataLayer.Entities;
using CommonDataLayer.Enum;
using DataAccessLayer;

namespace BusinessLogicLayer
{
    public class BaseBL<T> : IBaseBL<T> where T : BaseEntity
    {
        private IBaseDL<T> _baseDL;

        public BaseBL(IBaseDL<T> baseDL)
        {
            _baseDL = baseDL;
        }

        public virtual async Task<Guid> Add(T entity)
        {
            return await _baseDL.Add(entity);
        }

        public int Delete(List<Guid> ids)
        {
            return _baseDL.ChangeDeleteStatus(ids, true);
        }

        public int Restore(List<Guid> ids)
        {
            return _baseDL.ChangeDeleteStatus(ids, false);
        }

        public int DeleteHard(List<Guid> id)
        {
            return _baseDL.DeleteHard(id);
        }

        public IEnumerable<T> GetAll()
        {
            return _baseDL.GetAll();
        }

        public FilterResult<T> FilterData(FilterData filterData)
        {
            return _baseDL.FilterData(filterData);
        }

        public T GetById(Guid id)
        {
            return _baseDL.GetById(id);
        }

        public Guid Update(Guid id, T entity)
        {
            return _baseDL.Update(id, entity);
        }

        public static Payment GenerateBookingPayment(Booking booking)
        {
            Payment payment = new Payment();
            Service service = booking.Service;

            payment.Title = $"Đóng phí dịch vụ ${service.Name}";
            payment.ResidentId = booking.ResidentId;
            payment.BookingId = booking.BookingId;
            payment.PaymentType = PaymentType.Service;
            int days = (booking.EndDate - booking.StartDate).Days + 1;

            if (booking.BookingType == BookingType.Monthly)
            {
                int daysInMonth = DateTime.DaysInMonth(booking.EndDate.Year, booking.EndDate.Month);
                if (days < daysInMonth)
                {
                    payment.Amount = ((decimal)days / daysInMonth) * service.MonthlyPrice;
                }
                else if (days == daysInMonth)
                {
                    payment.Amount = service.MonthlyPrice;
                }
                else
                {
                    int leftDays = days - daysInMonth;
                    payment.Amount = service.MonthlyPrice + ((decimal)leftDays / daysInMonth) * service.MonthlyPrice;
                }
            }
            else
            {
                payment.Amount = service.Price * days;
            }

            return payment;
        }
    }
}
