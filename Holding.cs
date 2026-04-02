using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Stock_Dashboard
{
    internal class Holding
    // 計算後的結果(狀態)
    {
        public string StockId { get; set; }
        public int Quantity { get; set; }
        public decimal AvgCost { get; set; }
        public decimal RealizedPnL { get; set; }

        public decimal LatestPrice { get; set; }
        public decimal UnrealizedPnL { get; set; }
    }
}
