// Copyright 2024 Michael Conrad.
// Licensed under the Apache License, Version 2.0.
// See LICENSE file for details.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;

namespace DnsClient.Protocol
{
    /// <summary>
    /// A single service parameter (SvcParam) of a <see cref="SvcbRecord"/> or <see cref="HttpsRecord"/>,
    /// consisting of a <see cref="Key"/> and the raw wire format <see cref="Value"/>.
    /// </summary>
    /// <seealso href="https://www.rfc-editor.org/rfc/rfc9460#section-2.2">RFC 9460</seealso>
    [CLSCompliant(false)]
    public class SvcParameter
    {
        private readonly byte[] _value;

        /// <summary>
        /// Gets the key of the parameter.
        /// <para>
        /// The value might not be defined in <see cref="SvcParameterKey"/> if the key is not known by this library.
        /// </para>
        /// </summary>
        public SvcParameterKey Key { get; }

        /// <summary>
        /// Gets the raw wire format value of the parameter.
        /// </summary>
        public IReadOnlyList<byte> Value => _value;

        /// <summary>
        /// Gets the presentation format name of the <see cref="Key"/>, e.g. <c>alpn</c> or <c>key65000</c>.
        /// </summary>
        public string KeyName => GetKeyName(Key);

        /// <summary>
        /// Initializes a new instance of the <see cref="SvcParameter"/> class.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <param name="value">The raw wire format value.</param>
        /// <exception cref="ArgumentNullException">If <paramref name="value"/> is null.</exception>
        public SvcParameter(SvcParameterKey key, byte[] value)
        {
            Key = key;
            _value = value ?? throw new ArgumentNullException(nameof(value));
        }

        /// <summary>
        /// Gets the presentation format name of a <paramref name="key"/>, e.g. <c>alpn</c> or <c>key65000</c>.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <returns>The name of the key.</returns>
        public static string GetKeyName(SvcParameterKey key)
        {
            switch (key)
            {
                case SvcParameterKey.Mandatory:
                    return "mandatory";

                case SvcParameterKey.Alpn:
                    return "alpn";

                case SvcParameterKey.NoDefaultAlpn:
                    return "no-default-alpn";

                case SvcParameterKey.Port:
                    return "port";

                case SvcParameterKey.IPv4Hint:
                    return "ipv4hint";

                case SvcParameterKey.Ech:
                    return "ech";

                case SvcParameterKey.IPv6Hint:
                    return "ipv6hint";

                case SvcParameterKey.DohPath:
                    return "dohpath";

                case SvcParameterKey.Ohttp:
                    return "ohttp";

                default:
                    return "key" + ((ushort)key).ToString(CultureInfo.InvariantCulture);
            }
        }

        /// <summary>
        /// Gets the presentation format of the <see cref="Value"/> only, e.g. <c>h3,h2</c> for the <c>alpn</c> key.
        /// Returns an empty string if the value is empty.
        /// <para>
        /// If the value is not valid for a known key, the raw value is returned as escaped string.
        /// </para>
        /// </summary>
        /// <returns>The value in presentation format.</returns>
        public string ValueToString()
        {
            if (Value.Count == 0)
            {
                return string.Empty;
            }

            switch (Key)
            {
                case SvcParameterKey.Mandatory when TryGetKeys(out var keys):
                    return string.Join(",", keys.Select(GetKeyName));

                case SvcParameterKey.Alpn when TryGetValueList(out var values):
                    return string.Join(",", values.Select(p => EscapeString(EscapeValueListItem(p))));

                case SvcParameterKey.Port when TryGetUInt16(out var port):
                    return port.ToString(CultureInfo.InvariantCulture);

                case SvcParameterKey.IPv4Hint when TryGetAddresses(4, out var addresses):
                    return string.Join(",", addresses.Select(p => p.ToString()));

                case SvcParameterKey.IPv6Hint when TryGetAddresses(16, out var addresses):
                    return string.Join(",", addresses.Select(p => p.ToString()));

                case SvcParameterKey.Ech:
                    return Convert.ToBase64String(_value);

                default:
                    return EscapeString(Value);
            }
        }

        /// <summary>
        /// Returns the presentation format of the parameter, e.g. <c>alpn=h3,h2</c> or <c>no-default-alpn</c>.
        /// </summary>
        /// <returns>The parameter in presentation format.</returns>
        public override string ToString()
        {
            var value = ValueToString();
            return value.Length == 0 ? KeyName : KeyName + "=" + value;
        }

        // Checks the format of the value for known keys, see https://www.rfc-editor.org/rfc/rfc9460#section-2.2.
        // The values of unknown keys, "ech" (ECHConfigList) and "dohpath" (URI template) are not validated.
        internal bool HasValidValue()
        {
            switch (Key)
            {
                case SvcParameterKey.Mandatory:
                    // At least one key, in strictly increasing order and without "mandatory" itself.
                    if (!TryGetKeys(out var keys) || keys.Count == 0)
                    {
                        return false;
                    }

                    for (var i = 0; i < keys.Count; i++)
                    {
                        if (keys[i] == SvcParameterKey.Mandatory || (i > 0 && keys[i] <= keys[i - 1]))
                        {
                            return false;
                        }
                    }

                    return true;

                case SvcParameterKey.Alpn:
                    // At least one non-empty alpn-id, the length-value pairs must exactly fill the value.
                    return TryGetValueList(out var values) && values.Count > 0 && values.All(p => p.Length > 0);

                case SvcParameterKey.NoDefaultAlpn:
                case SvcParameterKey.Ohttp:
                    return Value.Count == 0;

                case SvcParameterKey.Port:
                    return Value.Count == 2;

                case SvcParameterKey.IPv4Hint:
                    return TryGetAddresses(4, out _);

                case SvcParameterKey.IPv6Hint:
                    return TryGetAddresses(16, out _);

                default:
                    return true;
            }
        }

        internal bool TryGetKeys(out IReadOnlyList<SvcParameterKey> keys)
        {
            keys = null;
            if (Value.Count % 2 != 0)
            {
                return false;
            }

            var result = new List<SvcParameterKey>(Value.Count / 2);
            for (var i = 0; i < Value.Count; i += 2)
            {
                result.Add((SvcParameterKey)(Value[i] << 8 | Value[i + 1]));
            }

            keys = result;
            return true;
        }

        internal bool TryGetValueList(out IReadOnlyList<byte[]> values)
        {
            values = null;
            var result = new List<byte[]>();
            var index = 0;
            while (index < Value.Count)
            {
                var length = Value[index++];
                if (index + length > Value.Count)
                {
                    return false;
                }

                result.Add(Slice(index, length));
                index += length;
            }

            values = result;
            return true;
        }

        internal bool TryGetUInt16(out ushort value)
        {
            value = 0;
            if (Value.Count != 2)
            {
                return false;
            }

            value = (ushort)(Value[0] << 8 | Value[1]);
            return true;
        }

        internal bool TryGetAddresses(int addressLength, out IReadOnlyList<IPAddress> addresses)
        {
            addresses = null;
            if (Value.Count == 0 || Value.Count % addressLength != 0)
            {
                return false;
            }

            var result = new List<IPAddress>(Value.Count / addressLength);
            for (var i = 0; i < Value.Count; i += addressLength)
            {
                result.Add(new IPAddress(Slice(i, addressLength)));
            }

            addresses = result;
            return true;
        }

        internal string GetUtf8String()
        {
            return Encoding.UTF8.GetString(_value);
        }

        private byte[] Slice(int index, int length)
        {
            var result = new byte[length];
            Buffer.BlockCopy(_value, index, result, 0, length);
            return result;
        }

        // Escapes ',' and '\' of a single value-list item, see https://www.rfc-editor.org/rfc/rfc9460#appendix-A.1
        private static List<byte> EscapeValueListItem(byte[] item)
        {
            var result = new List<byte>(item.Length);
            foreach (var b in item)
            {
                if (b == ',' || b == '\\')
                {
                    result.Add((byte)'\\');
                }

                result.Add(b);
            }

            return result;
        }

        // char-string escaping as defined in https://www.rfc-editor.org/rfc/rfc1035#section-5.1
        // Whitespace and non-printable characters are escaped as \DDD, so the value never needs to be quoted.
        private static string EscapeString(IReadOnlyList<byte> data)
        {
            var builder = new StringBuilder(data.Count);
            foreach (var b in data)
            {
                if (b <= 32 || b > 126)
                {
                    builder.Append('\\').Append(b.ToString("000", CultureInfo.InvariantCulture));
                }
                else if (b == '"' || b == '\\')
                {
                    builder.Append('\\').Append((char)b);
                }
                else
                {
                    builder.Append((char)b);
                }
            }

            return builder.ToString();
        }
    }
}
