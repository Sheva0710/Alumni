namespace Alumni.API.Common
{
    /// <summary>
    /// Yerel geliştirme (dotnet run) sırasında proje kök dizinindeki '.env' dosyasını okuyarak
    /// mevcut olmayan ortam değişkenlerini (ör. Mailtrap__ApiToken, Jwt__SecretKey) yükler.
    /// </summary>
    public static class DotEnvLoader
    {
        public static void Load()
        {
            var envPath = FindDotEnvFile();
            if (string.IsNullOrWhiteSpace(envPath) || !File.Exists(envPath))
            {
                return;
            }

            foreach (var rawLine in File.ReadAllLines(envPath))
            {
                var line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                {
                    continue;
                }

                var separatorIndex = line.IndexOf('=');
                if (separatorIndex <= 0)
                {
                    continue;
                }

                var key = line[..separatorIndex].Trim();
                var value = line[(separatorIndex + 1)..].Trim();

                if (value.Length >= 2 &&
                    ((value.StartsWith('"') && value.EndsWith('"')) ||
                     (value.StartsWith('\'') && value.EndsWith('\''))))
                {
                    value = value[1..^1];
                }

                if (!string.IsNullOrWhiteSpace(key) &&
                    string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
                {
                    Environment.SetEnvironmentVariable(key, value);
                }
            }
        }

        private static string? FindDotEnvFile()
        {
            var current = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (current != null)
            {
                var candidate = Path.Combine(current.FullName, ".env");
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                if (File.Exists(Path.Combine(current.FullName, "Alumni.slnx")) ||
                    File.Exists(Path.Combine(current.FullName, "docker-compose.yml")))
                {
                    return candidate;
                }

                current = current.Parent;
            }

            return null;
        }
    }
}
