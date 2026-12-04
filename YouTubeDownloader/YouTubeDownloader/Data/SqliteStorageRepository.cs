using System.IO;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;

namespace YouTubeDownloader.Data;

public sealed class SqliteStorageRepository : IStorageRepository
{
    private readonly string _connectionString;
    private readonly ILogger<SqliteStorageRepository> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public SqliteStorageRepository(ILogger<SqliteStorageRepository> logger, string? customDatabasePath = null)
    {
        _logger = logger;
        var dbPath = customDatabasePath ?? GetDefaultDatabasePath();
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        }.ToString();
    }

    public static string GetDefaultDatabasePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "StreamVault", "YouTubeDownloader", "data.db");
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        const string sql = """
            CREATE TABLE IF NOT EXISTS DownloadQueue (
                Id TEXT PRIMARY KEY,
                VideoId TEXT NOT NULL,
                SourceUrl TEXT NOT NULL,
                Title TEXT NOT NULL,
                ChannelName TEXT NOT NULL,
                ThumbnailUrl TEXT NOT NULL,
                DurationTicks INTEGER NULL,
                CreatedAt TEXT NOT NULL,
                Status INTEGER NOT NULL,
                ProgressPercentage REAL NOT NULL,
                DownloadedBytes INTEGER NOT NULL,
                TotalBytes INTEGER NOT NULL,
                OutputFilePath TEXT NULL,
                ErrorMessage TEXT NULL,
                ErrorCategory INTEGER NULL,
                RetryCount INTEGER NOT NULL,
                OptionsJson TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS DownloadHistory (
                Id TEXT PRIMARY KEY,
                VideoId TEXT NOT NULL,
                SourceUrl TEXT NOT NULL,
                Title TEXT NOT NULL,
                ChannelName TEXT NOT NULL,
                ThumbnailUrl TEXT NOT NULL,
                Format TEXT NOT NULL,
                Quality TEXT NOT NULL,
                FileSizeBytes INTEGER NOT NULL,
                DurationTicks INTEGER NULL,
                Status INTEGER NOT NULL,
                OutputFilePath TEXT NULL,
                PlaylistTitle TEXT NULL,
                ErrorMessage TEXT NULL,
                SerializedOptionsJson TEXT NOT NULL,
                Timestamp TEXT NOT NULL
            );
            """;

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DownloadTaskItem>> LoadPersistedQueueAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<DownloadTaskItem>();
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM DownloadQueue ORDER BY CreatedAt ASC;";

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            try
            {
                var optionsJson = reader.GetString(reader.GetOrdinal("OptionsJson"));
                var options = JsonSerializer.Deserialize<DownloadOptions>(optionsJson, JsonOptions) ?? new DownloadOptions();

                var persistedStatus = (DownloadStatus)reader.GetInt32(reader.GetOrdinal("Status"));
                // Any in-flight download interrupted by an unexpected app exit resumes as Queued or Paused
                var restoredStatus = persistedStatus is DownloadStatus.FetchingStreams or DownloadStatus.Downloading or DownloadStatus.Converting or DownloadStatus.Tagging
                    ? DownloadStatus.Queued
                    : persistedStatus;

                var durationOrdinal = reader.GetOrdinal("DurationTicks");
                TimeSpan? duration = reader.IsDBNull(durationOrdinal) ? null : TimeSpan.FromTicks(reader.GetInt64(durationOrdinal));

                var errCatOrdinal = reader.GetOrdinal("ErrorCategory");
                ErrorCategory? errCat = reader.IsDBNull(errCatOrdinal) ? null : (ErrorCategory)reader.GetInt32(errCatOrdinal);

                var item = new DownloadTaskItem
                {
                    Id = Guid.Parse(reader.GetString(reader.GetOrdinal("Id"))),
                    VideoId = reader.GetString(reader.GetOrdinal("VideoId")),
                    SourceUrl = reader.GetString(reader.GetOrdinal("SourceUrl")),
                    Title = reader.GetString(reader.GetOrdinal("Title")),
                    ChannelName = reader.GetString(reader.GetOrdinal("ChannelName")),
                    ThumbnailUrl = reader.GetString(reader.GetOrdinal("ThumbnailUrl")),
                    Duration = duration,
                    CreatedAt = DateTimeOffset.Parse(reader.GetString(reader.GetOrdinal("CreatedAt"))),
                    Options = options,
                    Status = restoredStatus,
                    ProgressPercentage = reader.GetDouble(reader.GetOrdinal("ProgressPercentage")),
                    DownloadedBytes = reader.GetInt64(reader.GetOrdinal("DownloadedBytes")),
                    TotalBytes = reader.GetInt64(reader.GetOrdinal("TotalBytes")),
                    OutputFilePath = reader.IsDBNull(reader.GetOrdinal("OutputFilePath")) ? null : reader.GetString(reader.GetOrdinal("OutputFilePath")),
                    ErrorMessage = reader.IsDBNull(reader.GetOrdinal("ErrorMessage")) ? null : reader.GetString(reader.GetOrdinal("ErrorMessage")),
                    ErrorCategory = errCat,
                    RetryCount = reader.GetInt32(reader.GetOrdinal("RetryCount"))
                };

                results.Add(item);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Skipped corrupt persisted queue row.");
            }
        }

        return results;
    }

    public async Task SaveQueueItemAsync(DownloadTaskItem item, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO DownloadQueue (
                Id, VideoId, SourceUrl, Title, ChannelName, ThumbnailUrl, DurationTicks, CreatedAt,
                Status, ProgressPercentage, DownloadedBytes, TotalBytes, OutputFilePath,
                ErrorMessage, ErrorCategory, RetryCount, OptionsJson
            )
            VALUES (
                $id, $videoId, $sourceUrl, $title, $channel, $thumb, $durationTicks, $createdAt,
                $status, $progress, $downloaded, $total, $outputPath,
                $errMsg, $errCat, $retryCount, $optionsJson
            )
            ON CONFLICT(Id) DO UPDATE SET
                Status = excluded.Status,
                ProgressPercentage = excluded.ProgressPercentage,
                DownloadedBytes = excluded.DownloadedBytes,
                TotalBytes = excluded.TotalBytes,
                OutputFilePath = excluded.OutputFilePath,
                ErrorMessage = excluded.ErrorMessage,
                ErrorCategory = excluded.ErrorCategory,
                RetryCount = excluded.RetryCount;
            """;

        cmd.Parameters.AddWithValue("$id", item.Id.ToString());
        cmd.Parameters.AddWithValue("$videoId", item.VideoId);
        cmd.Parameters.AddWithValue("$sourceUrl", item.SourceUrl);
        cmd.Parameters.AddWithValue("$title", item.Title);
        cmd.Parameters.AddWithValue("$channel", item.ChannelName);
        cmd.Parameters.AddWithValue("$thumb", item.ThumbnailUrl);
        cmd.Parameters.AddWithValue("$durationTicks", item.Duration.HasValue ? item.Duration.Value.Ticks : DBNull.Value);
        cmd.Parameters.AddWithValue("$createdAt", item.CreatedAt.ToString("O"));
        cmd.Parameters.AddWithValue("$status", (int)item.Status);
        cmd.Parameters.AddWithValue("$progress", item.ProgressPercentage);
        cmd.Parameters.AddWithValue("$downloaded", item.DownloadedBytes);
        cmd.Parameters.AddWithValue("$total", item.TotalBytes);
        cmd.Parameters.AddWithValue("$outputPath", (object?)item.OutputFilePath ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$errMsg", (object?)item.ErrorMessage ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$errCat", item.ErrorCategory.HasValue ? (int)item.ErrorCategory.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$retryCount", item.RetryCount);
        cmd.Parameters.AddWithValue("$optionsJson", JsonSerializer.Serialize(item.Options, JsonOptions));

        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteQueueItemAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM DownloadQueue WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", taskId.ToString());
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DownloadHistoryEntry>> LoadHistoryAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<DownloadHistoryEntry>();
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM DownloadHistory ORDER BY Timestamp DESC;";

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var durationOrdinal = reader.GetOrdinal("DurationTicks");
            TimeSpan? duration = reader.IsDBNull(durationOrdinal) ? null : TimeSpan.FromTicks(reader.GetInt64(durationOrdinal));

            results.Add(new DownloadHistoryEntry
            {
                Id = Guid.Parse(reader.GetString(reader.GetOrdinal("Id"))),
                VideoId = reader.GetString(reader.GetOrdinal("VideoId")),
                SourceUrl = reader.GetString(reader.GetOrdinal("SourceUrl")),
                Title = reader.GetString(reader.GetOrdinal("Title")),
                ChannelName = reader.GetString(reader.GetOrdinal("ChannelName")),
                ThumbnailUrl = reader.GetString(reader.GetOrdinal("ThumbnailUrl")),
                Format = reader.GetString(reader.GetOrdinal("Format")),
                Quality = reader.GetString(reader.GetOrdinal("Quality")),
                FileSizeBytes = reader.GetInt64(reader.GetOrdinal("FileSizeBytes")),
                Duration = duration,
                Status = (DownloadStatus)reader.GetInt32(reader.GetOrdinal("Status")),
                OutputFilePath = reader.IsDBNull(reader.GetOrdinal("OutputFilePath")) ? null : reader.GetString(reader.GetOrdinal("OutputFilePath")),
                PlaylistTitle = reader.IsDBNull(reader.GetOrdinal("PlaylistTitle")) ? null : reader.GetString(reader.GetOrdinal("PlaylistTitle")),
                ErrorMessage = reader.IsDBNull(reader.GetOrdinal("ErrorMessage")) ? null : reader.GetString(reader.GetOrdinal("ErrorMessage")),
                SerializedOptionsJson = reader.GetString(reader.GetOrdinal("SerializedOptionsJson")),
                Timestamp = DateTimeOffset.Parse(reader.GetString(reader.GetOrdinal("Timestamp")))
            });
        }

        return results;
    }

    public async Task AddHistoryEntryAsync(DownloadHistoryEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO DownloadHistory (
                Id, VideoId, SourceUrl, Title, ChannelName, ThumbnailUrl, Format, Quality,
                FileSizeBytes, DurationTicks, Status, OutputFilePath, PlaylistTitle,
                ErrorMessage, SerializedOptionsJson, Timestamp
            )
            VALUES (
                $id, $videoId, $sourceUrl, $title, $channel, $thumb, $format, $quality,
                $size, $durationTicks, $status, $outputPath, $playlistTitle,
                $errMsg, $optionsJson, $timestamp
            )
            ON CONFLICT(Id) DO UPDATE SET
                Status = excluded.Status,
                FileSizeBytes = excluded.FileSizeBytes,
                OutputFilePath = excluded.OutputFilePath,
                ErrorMessage = excluded.ErrorMessage,
                Timestamp = excluded.Timestamp;
            """;

        cmd.Parameters.AddWithValue("$id", entry.Id.ToString());
        cmd.Parameters.AddWithValue("$videoId", entry.VideoId);
        cmd.Parameters.AddWithValue("$sourceUrl", entry.SourceUrl);
        cmd.Parameters.AddWithValue("$title", entry.Title);
        cmd.Parameters.AddWithValue("$channel", entry.ChannelName);
        cmd.Parameters.AddWithValue("$thumb", entry.ThumbnailUrl);
        cmd.Parameters.AddWithValue("$format", entry.Format);
        cmd.Parameters.AddWithValue("$quality", entry.Quality);
        cmd.Parameters.AddWithValue("$size", entry.FileSizeBytes);
        cmd.Parameters.AddWithValue("$durationTicks", entry.Duration.HasValue ? entry.Duration.Value.Ticks : DBNull.Value);
        cmd.Parameters.AddWithValue("$status", (int)entry.Status);
        cmd.Parameters.AddWithValue("$outputPath", (object?)entry.OutputFilePath ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$playlistTitle", (object?)entry.PlaylistTitle ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$errMsg", (object?)entry.ErrorMessage ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$optionsJson", entry.SerializedOptionsJson);
        cmd.Parameters.AddWithValue("$timestamp", entry.Timestamp.ToString("O"));

        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteHistoryEntryAsync(Guid entryId, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM DownloadHistory WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", entryId.ToString());
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task ClearHistoryAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM DownloadHistory;";
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }
}
