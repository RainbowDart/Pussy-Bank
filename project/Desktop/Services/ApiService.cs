using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Desktop.Models;

namespace Desktop.Services
{
    public sealed class ApiException : Exception
    {
        public ApiException(string message, int statusCode = 0, bool isNetworkError = false)
            : base(message)
        {
            StatusCode = statusCode;
            IsNetworkError = isNetworkError;
        }

        public int StatusCode { get; private set; }

        public bool IsNetworkError { get; private set; }
    }

    /// <summary>
    /// Single HTTP entry point for the API. Adds the JWT header, normalises errors and
    /// deserialises camelCase JSON into the model contract.
    /// </summary>
    public static class ApiService
    {
        private static readonly HttpClient Client;
        private static readonly string ServiceBaseUrl;

        static ApiService()
        {
            string configured = ConfigurationManager.AppSettings["ApiBaseUrl"];
            if (string.IsNullOrWhiteSpace(configured))
                configured = "http://localhost:5088/api/";

            configured = configured.Trim();
            if (!configured.EndsWith("/", StringComparison.Ordinal))
                configured += "/";

            ServiceBaseUrl = configured;

            Client = new HttpClient
            {
                BaseAddress = new Uri(ServiceBaseUrl),
                Timeout = TimeSpan.FromSeconds(30)
            };
            Client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        public static string BaseUrl
        {
            get { return ServiceBaseUrl; }
        }

        public static async Task<List<T>> GetListAsync<T>(string path)
        {
            string text = await GetRawAsync(path, HttpMethod.Get).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(text))
                return new List<T>();

            List<T> items = Deserialize<List<T>>(text) as List<T>;
            return items ?? new List<T>();
        }

        public static async Task<T> GetAsync<T>(string path)
        {
            string text = await GetRawAsync(path, HttpMethod.Get).ConfigureAwait(false);
            return DeserializeOrEmpty<T>(text);
        }

        public static async Task<TResponse> PostAsync<TRequest, TResponse>(string path, TRequest body)
        {
            string text = await SendForTextAsync(HttpMethod.Post, path, body).ConfigureAwait(false);
            return DeserializeOrEmpty<TResponse>(text);
        }

        public static async Task PostAsync<TRequest>(string path, TRequest body)
        {
            await SendForTextAsync(HttpMethod.Post, path, body).ConfigureAwait(false);
        }

        public static async Task PatchAsync(string path)
        {
            await SendForTextAsync(new HttpMethod("PATCH"), path, null).ConfigureAwait(false);
        }

        public static async Task PatchAsync<TRequest>(string path, TRequest body)
        {
            await SendForTextAsync(new HttpMethod("PATCH"), path, body).ConfigureAwait(false);
        }

        public static async Task<TResponse> PatchAsync<TRequest, TResponse>(string path, TRequest body)
        {
            string text = await SendForTextAsync(new HttpMethod("PATCH"), path, body).ConfigureAwait(false);
            return DeserializeOrEmpty<TResponse>(text);
        }

        public static async Task DeleteAsync(string path)
        {
            await SendForTextAsync(HttpMethod.Delete, path, null).ConfigureAwait(false);
        }

        // -----------------------------------------------------------------

        private static async Task<string> GetRawAsync(string path, HttpMethod method)
        {
            using (HttpResponseMessage response = await SendCoreAsync(method, path, null).ConfigureAwait(false))
            {
                return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            }
        }

        private static async Task<string> SendForTextAsync(HttpMethod method, string path, object body)
        {
            using (HttpResponseMessage response = await SendCoreAsync(method, path, body).ConfigureAwait(false))
            {
                if (response.StatusCode == HttpStatusCode.NoContent)
                    return null;

                return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            }
        }

        private static async Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string path, object body)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ApiException("Не указан адрес запроса к API.");

            HttpRequestMessage request = new HttpRequestMessage(method, path.TrimStart('/'));

            if (body != null)
            {
                string json;
                try
                {
                    json = Serialize(body);
                }
                catch (Exception)
                {
                    throw new ApiException("Не удалось сформировать тело запроса.");
                }

                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            if (!string.IsNullOrWhiteSpace(SessionService.Token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", SessionService.Token);

            HttpResponseMessage response;
            try
            {
                response = await Client.SendAsync(request).ConfigureAwait(false);
            }
            catch (TaskCanceledException)
            {
                request.Dispose();
                throw new ApiException("Сервер не ответил вовремя. Повторите попытку.");
            }
            catch (HttpRequestException)
            {
                request.Dispose();
                throw new ApiException(
                    "Не удалось подключиться к API. Убедитесь, что сервер запущен по адресу " + ServiceBaseUrl,
                    0,
                    true);
            }
            catch (Exception)
            {
                request.Dispose();
                throw new ApiException("Не удалось выполнить запрос к серверу.", 0, true);
            }

            if (response.IsSuccessStatusCode)
            {
                request.Dispose();
                return response;
            }

            int statusCode = (int)response.StatusCode;
            string responseText = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            response.Dispose();
            request.Dispose();

            if (statusCode == 401 && !string.IsNullOrWhiteSpace(SessionService.Token))
                SessionService.SignOut("Сессия истекла. Выполните вход снова.", true);

            throw new ApiException(BuildErrorMessage(statusCode, responseText), statusCode);
        }

        private static string Serialize(object body)
        {
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(body.GetType());
            using (MemoryStream stream = new MemoryStream())
            {
                serializer.WriteObject(stream, body);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        private static T DeserializeOrEmpty<T>(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return default(T);

            try
            {
                return (T)Deserialize<T>(text);
            }
            catch (ApiException)
            {
                throw;
            }
            catch (Exception)
            {
                throw new ApiException("Сервер вернул ответ в неожиданном формате.");
            }
        }

        private static object Deserialize<T>(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            string clean = text.Trim();
            if (clean[0] == '\uFEFF')
                clean = clean.Substring(1).Trim();

            try
            {
                // JavaScriptSerializer understands both camelCase JSON and ISO-8601 dates,
                // while DataContractJsonSerializer on .NET Framework accepts only /Date(...)/.
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                return serializer.Deserialize<T>(clean);
            }
            catch (Exception)
            {
                throw new ApiException("Сервер вернул ответ в неожиданном формате.");
            }
        }

        private static string BuildErrorMessage(int statusCode, string responseText)
        {
            string parsed = TryExtractJsonMessage(responseText);
            if (!string.IsNullOrWhiteSpace(parsed))
            {
                parsed = parsed.Trim();
                if (parsed.Length > 500)
                    parsed = parsed.Substring(0, 500) + "...";
                return parsed;
            }

            if (!string.IsNullOrWhiteSpace(responseText))
            {
                string plain = responseText.Trim();
                if (plain.Length > 0 && plain.Length <= 500 &&
                    plain[0] != '{' && plain[0] != '[' && plain[0] != '<')
                {
                    return plain;
                }
            }

            switch (statusCode)
            {
                case 400: return "Сервер отклонил запрос. Проверьте введённые данные.";
                case 401: return "Требуется авторизация.";
                case 403: return "Недостаточно прав для выполнения операции.";
                case 404: return "Запрашиваемый ресурс не найден.";
                case 409: return "Операция конфликтует с текущим состоянием данных.";
                default:
                    if (statusCode >= 500)
                        return "Внутренняя ошибка сервера. Повторите попытку позже.";
                    return "Ошибка сервера (код " + statusCode + ").";
            }
        }

        private static string TryExtractJsonMessage(string responseText)
        {
            if (string.IsNullOrWhiteSpace(responseText))
                return null;

            string text = responseText.Trim();
            if (text[0] == '\uFEFF')
                text = text.Substring(1).Trim();
            if (text.Length == 0)
                return null;

            if (text[0] != '{' && text[0] != '[' && text[0] != '"')
                return null;

            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                object data = serializer.DeserializeObject(text);
                List<string> messages = new List<string>();
                CollectMessages(data, messages, 0);

                if (messages.Count == 0)
                    return null;

                List<string> unique = new List<string>();
                foreach (string message in messages)
                {
                    if (!string.IsNullOrWhiteSpace(message) && !unique.Contains(message))
                        unique.Add(message);
                }

                if (unique.Count == 0)
                    return null;

                return string.Join(" ", unique.ToArray());
            }
            catch
            {
                return null;
            }
        }

        private static void CollectMessages(object data, List<string> messages, int depth)
        {
            if (data == null || depth > 4)
                return;

            string text = data as string;
            if (text != null)
            {
                text = text.Trim();
                if (text.Length > 0)
                    messages.Add(text);
                return;
            }

            Dictionary<string, object> dictionary = data as Dictionary<string, object>;
            if (dictionary != null)
            {
                object value;
                if (TryGet(dictionary, "message", out value))
                    CollectMessages(value, messages, depth + 1);

                if (TryGet(dictionary, "errors", out value))
                    CollectMessages(value, messages, depth + 1);

                if (messages.Count == 0)
                {
                    if (TryGet(dictionary, "error", out value))
                        CollectMessages(value, messages, depth + 1);
                    if (messages.Count == 0 && TryGet(dictionary, "title", out value))
                        CollectMessages(value, messages, depth + 1);
                    if (messages.Count == 0 && TryGet(dictionary, "detail", out value))
                        CollectMessages(value, messages, depth + 1);
                }

                return;
            }

            object[] array = data as object[];
            if (array != null)
            {
                foreach (object item in array)
                    CollectMessages(item, messages, depth + 1);
            }
        }

        private static bool TryGet(Dictionary<string, object> dictionary, string key, out object value)
        {
            if (dictionary.TryGetValue(key, out value))
                return true;

            foreach (KeyValuePair<string, object> pair in dictionary)
            {
                if (string.Equals(pair.Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    value = pair.Value;
                    return true;
                }
            }

            value = null;
            return false;
        }
    }
}
