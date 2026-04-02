using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Globalization;
using System.Net.Http;

namespace Stock_Dashboard
{
    public class TwseClient
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        public async Task<List<StockPriceDailyItem>> GetMonthlyClosePricesAsync(string stockId, DateTime month)
        {
            if (string.IsNullOrWhiteSpace(stockId))
                throw new ArgumentException("stockId 不可為空");

            // TWSE 這個端點通常用純股票代號，例如 2330、0050
            string pureStockId = stockId.Replace(".TW", "").Trim();

            // 只取月份，日通常填 01 即可
            string dateParam = month.ToString("yyyyMM01");

            string url = $"https://www.twse.com.tw/exchangeReport/STOCK_DAY?response=json&date={dateParam}&stockNo={pureStockId}";

            string json = await _httpClient.GetStringAsync(url);
            var result = JsonConvert.DeserializeObject<TwseStockDayResponse>(json);

            if (result == null)
                throw new Exception("TWSE 回傳為空");

            if (!string.Equals(result.Stat, "OK", StringComparison.OrdinalIgnoreCase))
                throw new Exception($"TWSE 回傳失敗：{result.Stat}");

            if (result.Fields == null || result.Data == null)
                throw new Exception("TWSE 回傳格式不完整");

            int dateIndex = result.Fields.FindIndex(f => f.Contains("日期"));
            int closeIndex = result.Fields.FindIndex(f => f.Contains("收盤價"));

            if (dateIndex < 0 || closeIndex < 0)
                throw new Exception("找不到日期或收盤價欄位");

            var prices = new List<StockPriceDailyItem>();

            foreach (var row in result.Data)
            {
                if (row.Count <= Math.Max(dateIndex, closeIndex))
                    continue;

                string twDate = row[dateIndex]?.Trim();
                string closeText = row[closeIndex]?.Trim();

                if (string.IsNullOrWhiteSpace(twDate) || string.IsNullOrWhiteSpace(closeText) || closeText == "--")
                    continue;

                DateTime tradeDate = ParseTwDate(twDate);
                decimal closePrice = ParseDecimal(closeText);

                prices.Add(new StockPriceDailyItem
                {
                    StockId = pureStockId,
                    TradeDate = tradeDate,
                    ClosePrice = closePrice
                });
            }

            return prices;
        }

        private static DateTime ParseTwDate(string twDate)
        {
            // 例如：115/03/26 -> 2026/03/26
            string[] parts = twDate.Split('/');
            if (parts.Length != 3)
                throw new Exception($"無法解析民國日期：{twDate}");

            int rocYear = int.Parse(parts[0]);
            int month = int.Parse(parts[1]);
            int day = int.Parse(parts[2]);

            int adYear = rocYear + 1911;
            return new DateTime(adYear, month, day);
        }

        private static decimal ParseDecimal(string value)
        {
            // 移除千分位逗號
            string cleaned = value.Replace(",", "");
            return decimal.Parse(cleaned, CultureInfo.InvariantCulture);
        }

        public async Task<decimal?> GetLatestClosePriceAsync(string stockId)
        {
            var prices = await GetMonthlyClosePricesAsync(stockId, DateTime.Today);

            if (prices == null || prices.Count == 0)
                return null;

            var latest = prices
                .OrderByDescending(p => p.TradeDate)
                .FirstOrDefault();

            return latest?.ClosePrice;
        }
    }
}