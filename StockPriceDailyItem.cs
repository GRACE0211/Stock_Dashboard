using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// 1把TWSE傳回來的JSON轉成系統可以用的格式

namespace Stock_Dashboard
{
    public class StockPriceDailyItem
    {
        public string StockId { get; set; }

        public DateTime TradeDate { get; set; }

        public decimal ClosePrice { get; set; }
    }
}