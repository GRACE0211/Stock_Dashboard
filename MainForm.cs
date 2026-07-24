using MySql.Data.MySqlClient;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Stock_Dashboard
{
    

    public partial class MainForm : Form
    {
        private string connectionString = "server=127.0.0.1;port=3306;user=root;password=0905656870;database=stock_dashboard;Charset=utf8;";
        private Dictionary<string, Holding> holdings;
        public MainForm()
        {
            InitializeComponent();
        }

        private async void MainForm_Load(object sender, EventArgs e)
        {
            await LoadDashboard();
        }

        private void SetPnLColor(Label lbl, decimal value)
        {
            if(value > 0)
            {
                lbl.ForeColor = Color.FromArgb(220, 0, 0);
                lbl.Text = $"▲ +  {value:N2}";
            }
            else if(value < 0)
            {
                lbl.ForeColor = Color.FromArgb(0, 150, 0);
                lbl.Text = $"▼ {value:N2}";
            }
            else
            {
                lbl.ForeColor = Color.Black;
                lbl.Text = $"{value:N2}";
            }
        }
        // for報酬率
        private void SetPnLPercentStyle(Label lbl, decimal value)
        {
            if (value > 0)
            {
                lbl.ForeColor = Color.FromArgb(220, 0, 0);
                lbl.Text = $"▲ +{value:P2}";
            }
            else if (value < 0)
            {
                lbl.ForeColor = Color.FromArgb(0, 150, 0);
                lbl.Text = $"▼ {value:P2}";
            }
            else
            {
                lbl.ForeColor = Color.Black;
                lbl.Text = $"{value:P2}";
            }
        }

        // 左上六個label
        private async Task LoadDashboard()
        {
            var transactions = GetTransactions();
            var holdings = CalculateHoldings(transactions);
            var latestPrices = await GetLatestPricesAsync();

            foreach (var h in holdings.Values)
            {
                if (latestPrices.ContainsKey(h.StockId))
                {
                    h.LatestPrice = latestPrices[h.StockId];
                    h.UnrealizedPnL = (h.LatestPrice - h.AvgCost) * h.Quantity;
                }
            }

            // 👉 表格
            var gridData = holdings.Values.Select(h => new
            {
                股票代號 = h.StockId,
                持股數 = h.Quantity,
                平均成本 = h.AvgCost,
                最新收盤價 = h.LatestPrice,
                未實現損益 = h.UnrealizedPnL
            }).ToList();

            dgvTest.DataSource = null;
            dgvTest.DataSource = gridData;

            dgvTest.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // 格式化
            dgvTest.Columns["平均成本"].DefaultCellStyle.Format = "N2";
            dgvTest.Columns["最新收盤價"].DefaultCellStyle.Format = "N2";
            dgvTest.Columns["未實現損益"].DefaultCellStyle.Format = "N2";


            // 👉 KPI
            // 已實現損益
            decimal totalRealized = holdings.Values.Sum(h => h.RealizedPnL);
            // 未實現損益
            decimal totalUnrealized = holdings.Values.Sum(h => h.UnrealizedPnL);
            // 總損益
            decimal totalPnL = totalRealized + totalUnrealized;
            // 總市值/持股總額
            decimal totalValue = holdings.Values.Sum(h => h.LatestPrice * h.Quantity);
            // 投資總成本
            decimal totalCost = holdings.Values.Sum(h => h.AvgCost * h.Quantity);
            // 總買入金額
            decimal totalBuy = transactions
                               .Where(t => t.TradeType == "BUY")
                               .Sum(t => t.Price * t.Quantity);
            // 投資報酬率 (已實現成本+未實現成本)/總成本
            decimal returnRate = totalBuy == 0 ? 0 : totalPnL / totalBuy;

            lblRealized.Text = $"{totalRealized:N2}";
            lblUnrealized.Text = $"{totalUnrealized:N2}";
            SetPnLColor(lblUnrealized,totalUnrealized);
            lblTotalPnL.Text = $"{totalPnL:N2}";
            SetPnLColor(lblTotalPnL, totalPnL);
            lblTotalValue.Text = $"{totalValue:N2}";
            lblReturnRate.Text = $"{returnRate:P2}";
            SetPnLPercentStyle(lblReturnRate, returnRate);
            lblTotalCost.Text = $"{totalCost:N2}";
            lblLastUpdate.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            // 👉 資產占比圓餅圖
            // 清空舊資料
            chartAssetAllocationPie.Series.Clear();
            chartAssetAllocationPie.Titles.Clear();

            // 新增 Series
            var series = new System.Windows.Forms.DataVisualization.Charting.Series();
            series.ChartType = System.Windows.Forms.DataVisualization.Charting.SeriesChartType.Pie;

            // 加資料
            foreach (var h in holdings.Values)
            {
                decimal value = h.LatestPrice * h.Quantity;

                if (value > 0)
                {
                    series.Points.AddXY(h.StockId, value);
                }
            }

            // 顯示標籤（百分比）
            series.Label = "#PERCENT{P1}";

            // 加到 chart
            chartAssetAllocationPie.Series.Add(series);

            // 標題
            chartAssetAllocationPie.Titles.Add("資產佔比");


        }


        private async void btnFetchTwse_Click(object sender, EventArgs e)
        {
            try
            {
                var client = new TwseClient();

                // 先測 2330 某個月份
                var prices = await client.GetMonthlyClosePricesAsync("2330", new DateTime(2026, 3, 1));

                Debug.WriteLine("=== TWSE 抓取結果 ===");

                foreach (var p in prices)
                {
                    Debug.WriteLine($"{p.StockId} | {p.TradeDate:yyyy-MM-dd} | {p.ClosePrice:F2}");
                }

                // 如果你要也可以先丟到表格看
                dgvTest2.DataSource = prices.ToList();

                MessageBox.Show($"抓取成功，共 {prices.Count} 筆");
            }
            catch (Exception ex)
            {
                MessageBox.Show("抓取失敗：\n" + ex.Message);
            }
        }



        // 從資料庫抓資料
        private List<Transaction> GetTransactions()
        {
            var list = new List<Transaction>();

            string query = @"
                SELECT stock_id, trade_date, trade_type, price, quantity
                FROM stock_transaction
                ORDER BY stock_id, trade_date, id;
            ";

            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                MySqlCommand cmd = new MySqlCommand(query, conn);
                MySqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    var tx = new Transaction
                    {
                        StockId = reader["stock_id"].ToString(),
                        TradeDate = Convert.ToDateTime(reader["trade_date"]),
                        TradeType = reader["trade_type"].ToString(),
                        Price = Convert.ToDecimal(reader["price"]),
                        Quantity = Convert.ToInt32(reader["quantity"])
                    };

                    list.Add(tx);
                }
            }

            return list;
        }

        // 抓出股票清單
        private List<string> GetStockIds()
        {
            var stockIds = new List<string>();

            string query = @"
                SELECT DISTINCT stock_id
                FROM stock_transaction
                ORDER BY stock_id;
            ";

            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        stockIds.Add(reader["stock_id"].ToString());
                    }
                }
            }

            return stockIds;
        }

        private async Task<Dictionary<string, decimal>> GetLatestPricesAsync()
        {
            var latestPrices = new Dictionary<string, decimal>();
            var stockIds = GetStockIds();
            var client = new TwseClient();

            foreach (var stockId in stockIds)
            {
                try
                {
                    var price = await client.GetLatestClosePriceAsync(stockId);

                    if (price.HasValue)
                    {
                        latestPrices[stockId] = price.Value;
                        System.Diagnostics.Debug.WriteLine($"{stockId} 最新收盤價: {price.Value:F2}");
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"{stockId} 查無價格");
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"{stockId} 抓取失敗: {ex.Message}");
                }
            }

            return latestPrices;
        }

        Dictionary<string, Holding> CalculateHoldings(List<Transaction> transactions)
        {
            var holdings = new Dictionary<string, Holding>();

            foreach (var tx in transactions)
            {
                // 如果這檔股票還沒出現 → 建立
                if (!holdings.ContainsKey(tx.StockId))
                {
                    holdings[tx.StockId] = new Holding
                    {
                        StockId = tx.StockId,
                        Quantity = 0,
                        AvgCost = 0,
                        //RealizedPnL = 0
                    };
                }

                var h = holdings[tx.StockId];

                // BUY
                if (tx.TradeType == "BUY")
                {
                    decimal totalCost = h.AvgCost * h.Quantity;
                    totalCost += tx.Price * tx.Quantity;

                    h.Quantity += tx.Quantity;
                    h.AvgCost = totalCost / h.Quantity;
                }

                // SELL
                else if (tx.TradeType == "SELL")
                {
                    // 已實現損益
                    h.RealizedPnL += (tx.Price - h.AvgCost) * tx.Quantity;
                    h.RealizedPnL = Math.Round(h.RealizedPnL, 2);

                    // 更新持股
                    h.Quantity -= tx.Quantity;

                    // 如果賣光
                    if (h.Quantity == 0)
                    {
                        h.AvgCost = 0;
                    }
                }
            }

            return holdings;
        }

        //private async void btnLoadDashboard_Click(object sender, EventArgs e)
        //{
        //    try
        //    {
        //        var transactions = GetTransactions();
        //        var holdings = CalculateHoldings(transactions);

        //        var latestPrices = await GetLatestPricesAsync();

        //        foreach (var h in holdings.Values)
        //        {
        //            if (latestPrices.ContainsKey(h.StockId))
        //            {
        //                h.LatestPrice = latestPrices[h.StockId];
        //                h.UnrealizedPnL = (h.LatestPrice - h.AvgCost) * h.Quantity;
        //            }
        //        }


        //        dgvTest.AutoGenerateColumns = true;
        //        dgvTest.DataSource = null;
        //        dgvTest.DataSource = holdings.Values.ToList();
        //        if (dgvTest.Columns["RealizePnL"] != null)
        //        {
        //            dgvTest.Columns["RealizePnL"].Visible = false;
        //        }
        //        foreach (DataGridViewColumn col in dgvTest.Columns)
        //        {
        //            System.Diagnostics.Debug.WriteLine($"Name={col.Name}, DataPropertyName={col.DataPropertyName}, HeaderText={col.HeaderText}");
        //        }
        //        dgvTest.Columns["StockId"].HeaderText = "股票代號";
        //        dgvTest.Columns["Quantity"].HeaderText = "持股數";
        //        dgvTest.Columns["AvgCost"].HeaderText = "平均成本";
        //        dgvTest.Columns["LatestPrice"].HeaderText = "最新收盤價";
        //        dgvTest.Columns["UnrealizedPnL"].HeaderText = "未實現損益";

        //        dgvTest.Columns["AvgCost"].DefaultCellStyle.Format = "N2";
        //        dgvTest.Columns["RealizedPnL"].DefaultCellStyle.Format = "N2";
        //        dgvTest.Columns["LatestPrice"].DefaultCellStyle.Format = "N2";
        //        dgvTest.Columns["UnrealizedPnL"].DefaultCellStyle.Format = "N2";
        //    }
        //    catch (Exception ex)
        //    {
        //        MessageBox.Show("載入失敗：\n" + ex.Message);
        //    }
        //}

        private async void btnTestLoad_Click(object sender, EventArgs e)
        {
            try
            {
                var transactions = GetTransactions();
                var holdings = CalculateHoldings(transactions);
                var latestPrices = await GetLatestPricesAsync();

                // 更新價格 + 未實現損益
                foreach (var h in holdings.Values)
                {
                    if (latestPrices.ContainsKey(h.StockId))
                    {
                        h.LatestPrice = latestPrices[h.StockId];
                        h.UnrealizedPnL = (h.LatestPrice - h.AvgCost) * h.Quantity;
                    }
                }

                // 👉 ⭐ 只挑要顯示的欄位
                var gridData = holdings.Values.Select(h => new
                {
                    股票代號 = h.StockId,
                    持股數 = h.Quantity,
                    平均成本 = h.AvgCost,
                    最新收盤價 = h.LatestPrice,
                    未實現損益 = h.UnrealizedPnL
                }).ToList();

                dgvTest.DataSource = null;
                dgvTest.DataSource = gridData;

                dgvTest.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

                // 格式化
                dgvTest.Columns["平均成本"].DefaultCellStyle.Format = "N2";
                dgvTest.Columns["最新收盤價"].DefaultCellStyle.Format = "N2";
                dgvTest.Columns["未實現損益"].DefaultCellStyle.Format = "N2";

                // 👉 Label 顯示已實現損益
                decimal totalRealized = holdings.Values.Sum(h => h.RealizedPnL);
                lblRealized.Text = $"{totalRealized:N2}";
                lblRealized.ForeColor = totalRealized >= 0 ? Color.Green : Color.Red;

                MessageBox.Show("載入成功！");
            }
            catch (Exception ex)
            {
                MessageBox.Show("錯誤：\n" + ex.Message);
            }
        }

        private async void btnUpdate_Click(object sender, EventArgs e)
        {
            await LoadDashboard();
        }
    }

}
