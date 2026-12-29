namespace MyEnglishAI.Application.Common;

/// <summary>Input was rejected. The message is Vietnamese and safe to show to the learner.</summary>
public class InputValidationException(string message) : Exception(message);

/// <summary>The AI service could not answer. The message is Vietnamese and safe to show.</summary>
public class AiUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

public static class Guard
{
    public static string RequiredText(string? value, string fieldName, int maxLength)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
            throw new InputValidationException($"Vui lòng nhập {fieldName}.");
        if (text.Length > maxLength)
            throw new InputValidationException($"Trường {fieldName} dài tối đa {maxLength} ký tự.");
        return text;
    }

    public static T DefinedEnum<T>(T value, string fieldName) where T : struct, Enum =>
        Enum.IsDefined(value) ? value : throw new InputValidationException($"Giá trị {fieldName} không hợp lệ.");
}
