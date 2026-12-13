using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shop.Interfaces.DTO
{
    public class DailySalesDto
    {
        public DateTime Date { get; set; }
        public int CheckCount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AverageCheck { get; set; }
    }
}
