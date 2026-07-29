using CommonDataLayer.Entities;
using DataAccessLayer;
using System;
using System.Collections.Generic;
using System.Text;

namespace BusinessLogicLayer
{
    public class BookingBL : BaseBL<Booking>, IBookingBL
    {
        private readonly IBookingDL _bookingDL;
        private readonly IPaymentDL _paymentDL;
        public BookingBL(IBookingDL bookingDL, IPaymentDL paymentDL) : base(bookingDL)
        {
            _bookingDL = bookingDL;
            _paymentDL = paymentDL;
        }

        public override async Task<Guid> Add(Booking entity)
        {
            Guid id = await base.Add(entity);
            return id;
        }
    }
}
