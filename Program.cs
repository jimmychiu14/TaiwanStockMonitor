using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;

namespace TaiwanStockMonitor
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== 台股即時報價監控 ===\n");
            
            // 設定要監控的股票代號
            var stockCodes = new List<string> { "2330", "2317", "2454", "2603", "3008" };
            Console.WriteLine($"監控股票：{string.Join(", ", stockCodes)}\n");
            
            using var httpClient = new HttpClient();
            
            while (true)
            {
                try
                {
                    foreach (var code in stockCodes)
                    {
                        var stockInfo = await FetchStockInfo(httpClient, code);
                        if (stockInfo != null)
                        {
                            DisplayStockInfo(stockInfo);
                        }
                    }
                    
                    Console.WriteLine($"\n[{DateTime.Now:HH:mm:ss}] 等待 10 秒後更新...\n");
                    await Task.Delay(10000); // 每 10 秒更新一次
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"錯誤：{ex.Message}");
                    await Task.Delay(5000);
                }
            }
        }
        
        static async Task<StockInfo?> FetchStockInfo(HttpClient client, string stockCode)
        {
            try
            {
                // 證交所即時報價 API（JSON 格式）
                var url = $"https://mis.twse.com.tw/stock/api/getStockInfo.jsp?ex_ch=tse_{stockCode}.tw&json=1&delay=0";
                var response = await client.GetStringAsync(url);
                
                var doc = JsonDocument.Parse(response);
                var msgArray = doc.RootElement.GetProperty("msgArray");
                
                if (msgArray.GetArrayLength() == 0)
                    return null;
                
                var data = msgArray[0];
                
                return new StockInfo
                {
                    Code = stockCode,
                    Name = GetStringOrDefault(data, "n"),
                    CurrentPrice = GetDecimalOrDefault(data, "z"),
                    Change = GetDecimalOrDefault(data, "z") - GetDecimalOrDefault(data, "y"),
                    ChangePercent = CalculateChangePercent(
                        GetDecimalOrDefault(data, "z"),
                        GetDecimalOrDefault(data, "y")
                    ),
                    Volume = GetLongOrDefault(data, "v"),
                    OpenPrice = GetDecimalOrDefault(data, "o"),
                    HighPrice = GetDecimalOrDefault(data, "h"),
                    LowPrice = GetDecimalOrDefault(data, "l"),
                    YesterdayClose = GetDecimalOrDefault(data, "y"),
                    Time = GetStringOrDefault(data, "t")
                };
            }
            catch
            {
                return null;
            }
        }
        
        static void DisplayStockInfo(StockInfo stock)
        {
            var changeColor = stock.Change >= 0 ? ConsoleColor.Red : ConsoleColor.Green;
            var changeSymbol = stock.Change >= 0 ? "▲" : "▼";
            
            Console.Write($"{stock.Code} {stock.Name,-10} ");
            Console.ForegroundColor = changeColor;
            Console.Write($"{stock.CurrentPrice,7:F2} {changeSymbol} {Math.Abs(stock.Change),6:F2} ({stock.ChangePercent,5:F2}%)");
            Console.ResetColor();
            Console.WriteLine($"  量:{stock.Volume / 1000,8:N0}張  高:{stock.HighPrice:F2}  低:{stock.LowPrice:F2}  開:{stock.OpenPrice:F2}  [{stock.Time}]");
        }
        
        static string GetStringOrDefault(JsonElement element, string key)
        {
            return element.TryGetProperty(key, out var value) ? value.GetString() ?? "" : "";
        }
        
        static decimal GetDecimalOrDefault(JsonElement element, string key)
        {
            if (element.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String)
            {
                var str = value.GetString();
                if (decimal.TryParse(str, out var result))
                    return result;
            }
            return 0;
        }
        
        static long GetLongOrDefault(JsonElement element, string key)
        {
            if (element.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String)
            {
                var str = value.GetString();
                if (long.TryParse(str, out var result))
                    return result;
            }
            return 0;
        }
        
        static decimal CalculateChangePercent(decimal current, decimal yesterday)
        {
            if (yesterday == 0) return 0;
            return ((current - yesterday) / yesterday) * 100;
        }
    }
    
    class StockInfo
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public decimal CurrentPrice { get; set; }
        public decimal Change { get; set; }
        public decimal ChangePercent { get; set; }
        public long Volume { get; set; }
        public decimal OpenPrice { get; set; }
        public decimal HighPrice { get; set; }
        public decimal LowPrice { get; set; }
        public decimal YesterdayClose { get; set; }
        public string Time { get; set; } = "";
    }
}
