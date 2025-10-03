using Microsoft.Extensions.Configuration;
using Serilog;
using System.Diagnostics;
using System.Linq;
using System.IO;

namespace IrMailSystem.Shared.Extensions
{
    /// <summary>
    /// Lightweight helper for Shared library to initialize or call Serilog without
    /// requiring changes across many files. Hosts (Api/Worker) should continue
    /// to configure Serilog centrally (recommended). This helper is optional and
    /// safe to call from library code when needed.
    /// </summary>
    public static class SharedSerilog
    {
        /// <summary>
        /// Initialize Serilog using the provided configuration. This will set the
        /// static Log.Logger. Call this only from the host (Program.cs) if you want
        /// Shared to configure its own logger from configuration.
        /// </summary>
        public static void InitializeFromConfiguration(IConfiguration configuration)
        {
            if (configuration == null) return;

            var cfg = new LoggerConfiguration()
                .ReadFrom.Configuration(configuration)
                .Enrich.FromLogContext();

            // If the configuration defines sinks (Console/File), they will be picked up.
            Log.Logger = cfg.CreateLogger();
        }

        // Convenience forwarders for quick use from library code.
        // These methods enrich the log entry with CallerFile and CallerLine properties
        // so the output can show which source file/line produced the log.
        public static void Information(string messageTemplate, params object[] propertyValues)
        {
            var (file, line, className) = GetCallerInfo();
            var fileName = file != null ? Path.GetFileName(file) : string.Empty;
            var logger = Log.ForContext("CallerFile", fileName).ForContext("CallerClass", className ?? string.Empty).ForContext("CallerLine", line);
            logger.Information(messageTemplate, propertyValues);
        }

        public static void Warning(string messageTemplate, params object[] propertyValues)
        {
            var (file, line, className) = GetCallerInfo();
            var fileName = file != null ? Path.GetFileName(file) : string.Empty;
            var logger = Log.ForContext("CallerFile", fileName).ForContext("CallerClass", className ?? string.Empty).ForContext("CallerLine", line);
            logger.Warning(messageTemplate, propertyValues);
        }

        public static void Warning(Exception ex, string messageTemplate, params object[] propertyValues)
        {
            var (file, line, className) = GetCallerInfo();
            var fileName = file != null ? Path.GetFileName(file) : string.Empty;
            var logger = Log.ForContext("CallerFile", fileName).ForContext("CallerClass", className ?? string.Empty).ForContext("CallerLine", line);
            logger.Warning(ex, messageTemplate, propertyValues);
        }

        public static void Error(Exception ex, string messageTemplate, params object[] propertyValues)
        {
            var (file, line, className) = GetCallerInfo();
            var fileName = file != null ? Path.GetFileName(file) : string.Empty;
            var logger = Log.ForContext("CallerFile", fileName).ForContext("CallerClass", className ?? string.Empty).ForContext("CallerLine", line);
            logger.Error(ex, messageTemplate, propertyValues);
        }

        public static void Debug(string messageTemplate, params object[] propertyValues)
        {
            var (file, line, className) = GetCallerInfo();
            var fileName = file != null ? Path.GetFileName(file) : string.Empty;
            var logger = Log.ForContext("CallerFile", fileName).ForContext("CallerClass", className ?? string.Empty).ForContext("CallerLine", line);
            logger.Debug(messageTemplate, propertyValues);
        }

        // Extract caller file path and line number by walking the stack trace and
        // returning the first frame outside of this helper class. This approach
        // avoids adding external packages and works for most development scenarios
        // (requires PDBs for precise file/line information in release builds).
        private static (string? file, int line, string? className) GetCallerInfo()
        {
            try
            {
                var st = new StackTrace(true);
                var frames = st.GetFrames();
                if (frames == null || frames.Length == 0) return (null, 0, null);

                foreach (var frame in frames)
                {
                    var method = frame.GetMethod();
                    if (method == null) continue;
                    var declaringType = method.DeclaringType;
                    if (declaringType == null) continue;
                    // Skip frames that originate from this helper class
                    if (declaringType == typeof(SharedSerilog)) continue;

                    var file = frame.GetFileName();
                    var line = frame.GetFileLineNumber();
                    var className = declaringType.Name;
                    return (file, line, className);
                }
            }
            catch
            {
                // Best-effort; swallow any exceptions to avoid interfering with app logic
            }

            return (null, 0, null);
        }
    }
}
