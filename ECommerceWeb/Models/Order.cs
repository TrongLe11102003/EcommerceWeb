using System;
using System.Collections.Generic;

namespace ECommerceWeb.Models;

public partial class Order
{
    public int Id { get; set; }

    public Guid BuyerId { get; set; }

    public DateTime OrderDate { get; set; }

    public decimal TotalAmount { get; set; }

    public string Status { get; set; } = null!;

    public virtual User Buyer { get; set; } = null!;

    public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
}
