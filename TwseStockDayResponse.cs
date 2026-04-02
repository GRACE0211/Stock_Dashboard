using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

// 原始的API資料(JSON檔)
namespace Stock_Dashboard
{
    internal class TwseStockDayResponse
    {
        [JsonProperty("stat")]
        public string Stat { get; set; }

        [JsonProperty("date")]
        public string Date { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; }

        [JsonProperty("fields")]
        public List<string> Fields { get; set; }

        [JsonProperty("data")]
        public List<List<string>> Data { get; set; }

        [JsonProperty("notes")]
        public List<string> Notes { get; set; }
    }
}
