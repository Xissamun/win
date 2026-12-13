namespace WinHello.Core.Abstractions;

/// <summary>Minimal logging facade used by domain and infrastructure code.</summary>
public interface IAppLogger
{
    void Debug(string message);

    void Info(string message);

    void Warning(string message);

    void Error(string message, Exception? exception = null);
}
