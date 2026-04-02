using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Stock_Dashboard
{
    internal class Transaction
    // 每一筆交易紀錄(原始資料)
    {
        public string StockId { get; set; }
        public DateTime TradeDate { get; set; }
        public string TradeType { get; set; } // BUY / SELL
        public decimal Price { get; set; }
        public int Quantity { get; set; }
    }
}
