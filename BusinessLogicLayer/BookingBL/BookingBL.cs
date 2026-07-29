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
            Booking booking = await _bookingDL.GetByIdAsync(id);
            if (booking.BookingType == CommonDataLayer.Enum.BookingType.Daily)
            {
                Payment payment = GenerateBookingPayment(booking);
                await _paymentDL.Add(payment);
            }

            return id;
        }
    }
}
