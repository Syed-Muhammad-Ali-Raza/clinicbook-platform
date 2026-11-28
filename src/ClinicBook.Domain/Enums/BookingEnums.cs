namespace ClinicBook.Domain.Enums;

/// <summary>Lifecycle states of an appointment.</summary>
public enum AppointmentStatus
{
    /// <summary>A temporary hold is active.</summary>
    Held = 0,

    /// <summary>The appointment is waiting for payment confirmation.</summary>
    PendingPayment = 1,

    /// <summary>The appointment is confirmed.</summary>
    Confirmed = 2,

    /// <summary>The appointment has taken place.</summary>
    Completed = 3,

    /// <summary>The appointment was cancelled.</summary>
    Cancelled = 4,

    /// <summary>The patient did not attend.</summary>
    NoShow = 5,

    /// <summary>The hold or pending payment expired.</summary>
    Expired = 6
}

/// <summary>Lifecycle states of a slot hold.</summary>
public enum SlotHoldStatus
{
    /// <summary>The hold is active until its expiry.</summary>
    Active = 0,

    /// <summary>The hold was explicitly released.</summary>
    Released = 1,

    /// <summary>The hold expired.</summary>
    Expired = 2
}

/// <summary>Lifecycle states of a payment.</summary>
public enum PaymentStatus
{
    /// <summary>Payment is awaiting provider confirmation.</summary>
    Pending = 0,

    /// <summary>Payment succeeded.</summary>
    Succeeded = 1,

    /// <summary>Payment failed.</summary>
    Failed = 2,

    /// <summary>Payment was fully refunded.</summary>
    Refunded = 3,

    /// <summary>Payment was partially refunded.</summary>
    PartiallyRefunded = 4
}

/// <summary>Lifecycle states of a refund.</summary>
public enum RefundStatus
{
    /// <summary>Refund is awaiting provider confirmation.</summary>
    Pending = 0,

    /// <summary>Refund succeeded.</summary>
    Succeeded = 1,

    /// <summary>Refund failed.</summary>
    Failed = 2
}
