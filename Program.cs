using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk;

namespace ItemMaster
{
    class Program
    {
        static async Task Main(string[] args)
        {
            // === Step 1: Connect to CRM ===
            var tenantId = "fbb638f0-fafd-4c4b-ae5c-e605daa44a1a";
            var clientId = "a8ec1c0c-8018-49be-a700-d2c2e5ba3635";
            var clientSecret = "1AC8Q~H1JPhpr6jMQAWsVUxGVlqbQQJvnIxbjadE";
            var scope = "https://mkuuatc.crm8.dynamics.com/.default";
            var tokenEndpoint = $"https://login.microsoftonline.com/{tenantId}/oauth2/v2.0/token";
            var crmURL = "https://mkuuatc.crm8.dynamics.com/";

            var http = new HttpClient();
            var body = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("grant_type", "client_credentials"),
                new KeyValuePair<string, string>("client_id", clientId),
                new KeyValuePair<string, string>("client_secret", clientSecret),
                new KeyValuePair<string, string>("scope", scope)
            });

            var responses = await http.PostAsync(tokenEndpoint, body);
            var Json = await responses.Content.ReadAsStringAsync();
            var token = JObject.Parse(Json)["access_token"].ToString();

            Console.WriteLine("**Token Success**" + "\n");

            // Define apiClient 
            var apiClient = new HttpClient();
            string apiUrl = $"{crmURL}/api/data/v9.2/";

            apiClient.BaseAddress = new Uri(apiUrl);
            apiClient.Timeout = TimeSpan.FromMinutes(5);

            apiClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            apiClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            // === Ste p 2: Connect to BC API ===
            string bcData = string.Empty;

            var handler = new HttpClientHandler
            {
                Credentials = new NetworkCredential("krishna.tiwari@mku.com", "Sharnam@2016", "mku"),
                PreAuthenticate = true,
                UseDefaultCredentials = false
            };

            using (var client = new HttpClient(handler))
            {
                client.BaseAddress = new Uri("https://bc-nav.mku.com:7048/BC230/ODataV4/Company('MKU%20LIMITED')/");
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                HttpResponseMessage response = await client.GetAsync("PreBidApi");
                if (response.IsSuccessStatusCode)
                {
                    bcData = await response.Content.ReadAsStringAsync();
                    Console.WriteLine("Fetched Item from BC.");

                    JObject json = JObject.Parse(bcData);
                    JArray items = (JArray)json["value"];

                    List<JObject> batchItems = new List<JObject>();
                    int batchSize = 25;
                    int batchDelayMs = 1000;

                    foreach (var item in items)
                    {
                        string No = item["No"]?.ToString();
                        string Base_Unit_of_Measure = item["Base_Unit_of_Measure"]?.ToString();
                        string Description = item["Description"]?.ToString();
                        string Description_2 = item["Description_2"]?.ToString();
                        decimal? Last_Purch_Price = item["Last_Purch_Price"]?.Value<decimal?>();
                        string Last_Purch_Qty = item["Last_Purch_Qty"]?.ToString();
                        string Last_Purch_Vend_Name = item["Last_Purch_Vend_Name"]?.ToString();
                        string Last_Purch_Vendor = item["Last_Purch_Vendor"]?.ToString();
                        string Safety_Lead_Time = item["Safety_Lead_Time"]?.ToString();
                        string Safety_Stock_Quantity = item["Safety_Stock_Quantity"]?.ToString();

                        // CRM query
                        string fetchUrl = $"mku_bcitemmasters?$select=mku_bcitemmasterid,mku_name&$filter=mku_name eq '{No}'";
                        var fetchRes = await apiClient.GetAsync(fetchUrl);
                        string fetchJson = await fetchRes.Content.ReadAsStringAsync();
                        JObject fetchObj = JObject.Parse(fetchJson);
                        JArray result = (JArray)fetchObj["value"];
                        string mkuName = result.FirstOrDefault()?["mku_name"]?.ToString();


                        string fetchUOM = $"uoms?$select=uomid,name&$filter=name eq '{Base_Unit_of_Measure}'";
                        var fetchRess = await apiClient.GetAsync(fetchUOM);
                        string fetchJsons = await fetchRess.Content.ReadAsStringAsync();
                        JObject fetchObjs = JObject.Parse(fetchJsons);
                        JArray uom_result = (JArray)fetchObjs["value"];

                        string fetchVendor = $"mku_customervendeors?$select=mku_customervendeorid,mku_name,mku_vendorno&$filter=mku_vendorno eq '{Last_Purch_Vendor}'";
                        var fetchVen = await apiClient.GetAsync(fetchVendor);
                        string fetchJsonVendor = await fetchVen.Content.ReadAsStringAsync();
                        JObject fetchObjV = JObject.Parse(fetchJsonVendor);
                        JArray vendor_result = (JArray)fetchObjV["value"];


                        //JObject uomRecord = (JObject)uom_result[0];
                        string uomId = (string)((JObject)uom_result?.FirstOrDefault())?["uomid"];

                        //JObject vendorRecord = (JObject)vendor_result[0];
                        //string vendorId = (string)vendorRecord["uomid"];
                        string vendorId = (string)((JObject)vendor_result?.FirstOrDefault())?["mku_customervendeorid"];

                        //if (result.Count > 0)
                        //{
                        //    // Update existing record
                        //    string itemRecordId = result[0]["mku_bcitemmasterid"].ToString();
                        //    //string vendor_no = result[0]["mku_vendorno"].ToString();

                        //    var newItem = new JObject
                        //    {
                        //        ["mku_name"] = No,
                        //        ["mku_itemname"] = Description,
                        //        ["mku_description2"] = Description_2,
                        //        ["mku_leadtime"] = Safety_Lead_Time,
                        //        ["mku_lastpurchasevendorcode"] = Last_Purch_Vendor,
                        //        ["mku_lastpurchaseqty"] = Last_Purch_Qty,
                        //        ["mku_lastpurchasepriceinr"] = Last_Purch_Price,
                        //        //["mku_UOM@odata.bind"] = "/uoms(" + uomId + ")",
                        //        //["mku_Lastpurchasesuplier@odata.bind"] = "/mku_customervendeors(" + vendorId + ")"
                        //    };
                        //    if (!string.IsNullOrEmpty(vendorId))
                        //    {
                        //        newItem["mku_Lastpurchasesuplier@odata.bind"] = $"/mku_customervendeors({vendorId})";
                        //    }
                        //    if (!string.IsNullOrEmpty(uomId))
                        //    {
                        //        newItem["mku_UOM@odata.bind"] = $"/uoms({uomId})";
                        //    }

                        //    var updateReq = new HttpRequestMessage(new HttpMethod("PATCH"), $"mku_bcitemmasters({itemRecordId})");
                        //    updateReq.Content = new StringContent(newItem.ToString(), Encoding.UTF8, "application/json");
                        //    var updateRes = await apiClient.SendAsync(updateReq);
                        //    Console.WriteLine($"Updated iTEM: {No}");
                        //    string error = await updateRes.Content.ReadAsStringAsync();
                        //    Console.WriteLine(error);


                        //}
                        if (result.Count > 0)
                        {
                            Console.WriteLine($"Skipped (Already Exists): {No}");
                            continue;
                        }

                        // yahan aaye matlab record exist nahi karta
                        if (uom_result.Count > 0 || vendor_result.Count > 0)
                        {
                            var newItem = new JObject
                            {
                                ["mku_name"] = No,
                                ["mku_itemname"] = Description,
                                ["mku_description2"] = Description_2,
                                ["mku_leadtime"] = Safety_Lead_Time,
                                ["mku_lastpurchasevendorcode"] = Last_Purch_Vendor,
                                ["mku_lastpurchaseqty"] = Last_Purch_Qty,
                                ["mku_lastpurchasepriceinr"] = Last_Purch_Price
                            };

                            if (!string.IsNullOrEmpty(vendorId))
                                newItem["mku_Lastpurchasesuplier@odata.bind"] =
                                    $"/mku_customervendeors({vendorId})";

                            if (!string.IsNullOrEmpty(uomId))
                                newItem["mku_UOM@odata.bind"] =
                                    $"/uoms({uomId})";

                            batchItems.Add(newItem);

                            if (batchItems.Count == batchSize)
                            {
                                await SendBatchToCRM(batchItems, apiClient);
                                batchItems.Clear();
                                await Task.Delay(batchDelayMs);
                            }
                        }
                    }
                    if (batchItems.Any())
                    {
                        await SendBatchToCRM(batchItems, apiClient);
                        batchItems.Clear();
                    }
                }
                else
                {
                    Console.WriteLine("BC API failed: " + response.StatusCode + "\n");
                }
            }
            Console.WriteLine("Sync Completed." + "\n");
            Console.ReadLine();
        }
        static async Task SendBatchToCRM(List<JObject> records, HttpClient apiClient)
        {
            string batchId = "batch_" + Guid.NewGuid();
            var content = new StringBuilder();

            foreach (var record in records)
            {
                content.AppendLine($"--{batchId}");
                content.AppendLine("Content-Type: application/http");
                content.AppendLine("Content-Transfer-Encoding: binary");
                content.AppendLine();
                content.AppendLine("POST /api/data/v9.2/mku_bcitemmasters HTTP/1.1");
                content.AppendLine("Content-Type: application/json");
                content.AppendLine();
                content.AppendLine(record.ToString());
            }

            content.AppendLine($"--{batchId}--");

            var request = new HttpRequestMessage(HttpMethod.Post, "$batch");
            request.Content = new StringContent(content.ToString());
            request.Content.Headers.ContentType =
                MediaTypeHeaderValue.Parse($"multipart/mixed;boundary={batchId}");

            var response = await apiClient.SendAsync(request);

            Console.WriteLine(
                $"Batch sent: {records.Count} | Status: {response.StatusCode}");
        }
    }
}
