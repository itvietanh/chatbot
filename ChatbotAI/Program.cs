using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Spectre.Console;

// mã hóa utf8
Console.OutputEncoding = Encoding.UTF8;

// Cấu hình API Key và URL key
const string ApiKey = "";
const string ApiUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent";
//setup model tiếng việt cho gemeniai
const string DefaultSystemInstruction = "Bạn là một trợ lý ảo thân thiện và chuyên nghiệp. Hãy trả lời bằng tiếng Việt.";

// các câu hỏi thường gặp (FAQ)
var faqData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    { "xin chào", "Xin chào! Tôi là Gemini Chatbot. Tôi có thể giúp gì cho bạn hôm nay?" },
    { "bạn là ai", "Tôi là một mô hình ngôn ngữ lớn được đào tạo bởi Google." },
    { "cách dùng", "Bạn chỉ cần nhập câu hỏi và nhấn Enter. Nhập 'thoát' hoặc 'exit' để dừng chương trình." },
    { "thời tiết", "Xin lỗi, tôi không thể tra cứu thời tiết trực tiếp. Vui lòng hỏi những câu hỏi về kiến thức chung." },
};

void DisplayMessage(string role, string message, Color color)
{
  if (string.IsNullOrWhiteSpace(message))
  {
    message = "Không nhận được phản hồi.";
  }

  var panel = new Panel(message.Trim())
      .Header($"[bold {color}]{role}[/]")
      .BorderColor(color)
      .Expand();

  AnsiConsole.WriteLine();
  AnsiConsole.Write(panel);
  AnsiConsole.WriteLine();
}

string CheckFaq(string input)
{
  foreach (var entry in faqData)
  {
    if (input.ToLower().Contains(entry.Key.ToLower()))
    {
      return entry.Value;
    }
  }
  return null; // Không tìm thấy
}

async Task<string> CallGeminiApi(string input)
{
  if (string.IsNullOrWhiteSpace(ApiKey))
  {
    return "LỖI: Vui lòng cung cấp API KEY Gemini'.";
  }

  using var client = new HttpClient();

  var requestBody = new
  {
    contents = new[]
      {
            new {
                parts = new[]
                {
                    new { text = input }
                }
            }
        },
    systemInstruction = new
    {
      parts = new[] { new { text = DefaultSystemInstruction } }
    }
  };

  try
  {
    var response = await client.PostAsJsonAsync(
        $"{ApiUrl}?key={ApiKey}",
        requestBody
    );

    if (!response.IsSuccessStatusCode)
    {
      var errorText = await response.Content.ReadAsStringAsync();
      return $"LỖI {response.StatusCode}: {errorText}";
    }

    var json = await response.Content.ReadAsStringAsync();

    using var doc = JsonDocument.Parse(json);
    var candidate = doc.RootElement
        .GetProperty("candidates")[0]
        .GetProperty("content")
        .GetProperty("parts")[0]
        .GetProperty("text")
        .GetString();

    return candidate ?? "Không có dữ liệu trả về.";
  }
  catch (Exception ex)
  {
    return $"LỖI: {ex.Message}";
  }
}


AnsiConsole.Clear();

AnsiConsole.Write(
    new FigletText("CHATBOT")
        .Centered()
        .Color(Color.Blue));

while (true)
{
  var input = AnsiConsole.Ask<string>("[bold]Nhập:[/] ");

  if (string.IsNullOrWhiteSpace(input))
  {
    continue;
  }

  // Lệnh thoát
  if (input.Equals("thoát", StringComparison.OrdinalIgnoreCase) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
  {
    Console.WriteLine();
    AnsiConsole.MarkupLine("[bold red]Tạm biệt! Hẹn gặp lại.[/]");
    Console.WriteLine();
    break;
  }

  string responseText = null;
  Color responseColor = Color.Default;
  string roleName = "BOT";

  // check FAQ
  responseText = CheckFaq(input);
  roleName = "Chatbot";

  if (responseText != null)
  {
    responseColor = Color.Green;
  }
  else
  {
    responseColor = Color.Fuchsia;
    responseText = await CallGeminiApi(input);
  }

  DisplayMessage(roleName, responseText, responseColor);
}
