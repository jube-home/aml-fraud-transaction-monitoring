/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Globalization;

namespace Jube.Rag.Embedding.Models
{
    public sealed class RagEmbeddingOptions
    {
        public const string EndpointSettingName = "AskJoobyEmbeddingApiEndpoint";

        public const string ApiKeySettingName = "AskJoobyEmbeddingApiKey";

        public const string ModelSettingName = "AskJoobyEmbeddingModel";

        public string? Endpoint { get; init; }

        public string? ApiKey { get; init; }

        public string? Model { get; init; }

        public int Dimensions { get; init; } = 1024;

        public bool RequestDimensions { get; init; }

        public int BatchSize { get; init; } = 64;

        public int MaxBatchChars { get; init; } = 120000;

        public int MaxInputChars { get; init; } = 16000;

        public int Concurrency { get; init; } = 8;

        public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(60);

        public TimeSpan BaseDelay { get; init; } = TimeSpan.FromSeconds(2);

        public TimeSpan MaxDelay { get; init; } = TimeSpan.FromSeconds(60);

        public TimeSpan MaxRetryAfter { get; init; } = TimeSpan.FromSeconds(120);

        public int MaxTransportRetries { get; init; } = 3;

        public int MaxRateLimitRetries { get; init; } = 5;

        public int MaxServerErrorRetries { get; init; } = 4;

        public int MaxSplittableServerErrorRetries { get; init; } = 1;

        public int MaxConsecutiveFailures { get; init; } = 6;

        public bool UseJitter { get; init; }

        public int MaxResponseBytes { get; init; } = 64 * 1024 * 1024;

        public bool IsConfigured => EmbeddingsUri is not null
                                    && !string.IsNullOrWhiteSpace(Model)
                                    && !string.IsNullOrWhiteSpace(ApiKey)
                                    && !ApiKey.Any(char.IsControl)
                                    && Dimensions > 0;

        public Uri? EmbeddingsUri
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Endpoint))
                {
                    return null;
                }

                var trimmed = Endpoint.Trim().TrimEnd('/');

                if (!trimmed.EndsWith("/embeddings", StringComparison.OrdinalIgnoreCase))
                {
                    trimmed += "/embeddings";
                }

                if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
                    || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
                    || !string.IsNullOrEmpty(uri.UserInfo))
                {
                    return null;
                }

                return uri;
            }
        }

        public static RagEmbeddingOptions FromSettings(Func<string, string?> read)
        {
            ArgumentNullException.ThrowIfNull(read);

            return new RagEmbeddingOptions
            {
                Endpoint = read(EndpointSettingName),
                ApiKey = read(ApiKeySettingName),
                Model = read(ModelSettingName)
            };
        }

        public override string ToString()
        {
            return string.Create(CultureInfo.InvariantCulture,
                $"RagEmbeddingOptions(Model={Model}, Dimensions={Dimensions}, BatchSize={BatchSize}, Concurrency={Concurrency}, Configured={IsConfigured})");
        }
    }
}
