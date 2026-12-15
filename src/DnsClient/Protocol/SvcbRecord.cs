// Copyright 2024 Michael Conrad.
// Licensed under the Apache License, Version 2.0.
// See LICENSE file for details.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;

namespace DnsClient.Protocol
{
    /*
    * RFC 9460  https://www.rfc-editor.org/rfc/rfc9460#section-2.2

    2.2.  RDATA Wire Format

        The RDATA for the SVCB RR consists of:

        *  a 2-octet field for SvcPriority as an integer in network byte
           order.

        *  the uncompressed, fully qualified TargetName, represented as a
           sequence of length-prefixed labels per Section 3.1 of [RFC1035].

        *  the SvcParams, consuming the remainder of the record (so smaller
           than 65535 octets and constrained by the RDATA and DNS message
           sizes).

        When the list of SvcParams is non-empty, it contains a series of
        SvcParamKey=SvcParamValue pairs, represented as:

        *  a 2-octet field containing the SvcParamKey as an integer in
           network byte order.  (See Section 14.3.2 for the defined values.)

        *  a 2-octet field containing the length of the SvcParamValue as an
           integer between 0 and 65535 in network byte order.

        *  an octet string of this length whose contents are the SvcParamValue
           in a format determined by the SvcParamKey.

        SvcParamKeys SHALL appear in increasing numeric order.
    */

    /// <summary>
    /// A <see cref="DnsResourceRecord"/> representing a general purpose service binding (SVCB) record.
    /// <para>
    /// The SVCB record facilitates the lookup of information needed to make connections to network services.
    /// A record with <see cref="Priority"/> <c>0</c> is in AliasMode, all other records are in ServiceMode.
    /// </para>
    /// </summary>
    /// <seealso href="https://www.rfc-editor.org/rfc/rfc9460">RFC 9460</seealso>
    /// <seealso cref="HttpsRecord"/>
    [CLSCompliant(false)]
    public class SvcbRecord : DnsResourceRecord
    {
        /// <summary>
        /// Gets the priority (SvcPriority) of this record relative to others, with lower values preferred.
        /// A value of <c>0</c> indicates AliasMode.
        /// </summary>
        public ushort Priority { get; }

        /// <summary>
        /// Gets the domain name of either the alias target (for AliasMode) or the alternative endpoint (for ServiceMode).
        /// <para>
        /// A value of <c>.</c> means the owner name of the record (AliasMode: no service is available).
        /// </para>
        /// </summary>
        public DnsString TargetName { get; }

        /// <summary>
        /// Gets the service parameters (SvcParams) in the order they appear in the record.
        /// </summary>
        public IReadOnlyList<SvcParameter> Parameters { get; }

        /// <summary>
        /// Gets a value indicating whether the record is in AliasMode (<see cref="Priority"/> is <c>0</c>).
        /// </summary>
        public bool IsAliasMode => Priority == 0;

        /// <summary>
        /// Gets the keys of the <c>mandatory</c> parameter or an empty list if not present.
        /// </summary>
        public IReadOnlyList<SvcParameterKey> Mandatory =>
            GetParameter(SvcParameterKey.Mandatory) is SvcParameter p && p.TryGetKeys(out var keys) ? keys : Array.Empty<SvcParameterKey>();

        /// <summary>
        /// Gets the ALPN identifiers of the <c>alpn</c> parameter, e.g. <c>h3</c> and <c>h2</c>, or an empty list if not present.
        /// </summary>
        public IReadOnlyList<string> Alpn =>
            GetParameter(SvcParameterKey.Alpn) is SvcParameter p && p.TryGetValueList(out var values)
                ? values.Select(v => System.Text.Encoding.UTF8.GetString(v)).ToArray()
                : Array.Empty<string>();

        /// <summary>
        /// Gets a value indicating whether the <c>no-default-alpn</c> parameter is present.
        /// </summary>
        public bool NoDefaultAlpn => GetParameter(SvcParameterKey.NoDefaultAlpn) != null;

        /// <summary>
        /// Gets the value of the <c>port</c> parameter or <c>null</c> if not present.
        /// </summary>
        public ushort? Port =>
            GetParameter(SvcParameterKey.Port) is SvcParameter p && p.TryGetUInt16(out var port) ? port : (ushort?)null;

        /// <summary>
        /// Gets the addresses of the <c>ipv4hint</c> parameter or an empty list if not present.
        /// </summary>
        public IReadOnlyList<IPAddress> IPv4Hints =>
            GetParameter(SvcParameterKey.IPv4Hint) is SvcParameter p && p.TryGetAddresses(4, out var addresses) ? addresses : Array.Empty<IPAddress>();

        /// <summary>
        /// Gets the addresses of the <c>ipv6hint</c> parameter or an empty list if not present.
        /// </summary>
        public IReadOnlyList<IPAddress> IPv6Hints =>
            GetParameter(SvcParameterKey.IPv6Hint) is SvcParameter p && p.TryGetAddresses(16, out var addresses) ? addresses : Array.Empty<IPAddress>();

        /// <summary>
        /// Gets the raw ECHConfigList of the <c>ech</c> parameter or <c>null</c> if not present.
        /// </summary>
        public IReadOnlyList<byte> Ech => GetParameter(SvcParameterKey.Ech)?.Value;

        /// <summary>
        /// Gets the URI template of the <c>dohpath</c> parameter, e.g. <c>/dns-query{?dns}</c>, or <c>null</c> if not present.
        /// </summary>
        /// <seealso href="https://www.rfc-editor.org/rfc/rfc9461">RFC 9461</seealso>
        public string DohPath => GetParameter(SvcParameterKey.DohPath)?.GetUtf8String();

        /// <summary>
        /// Gets a value indicating whether the <c>ohttp</c> parameter is present.
        /// </summary>
        /// <seealso href="https://www.rfc-editor.org/rfc/rfc9540">RFC 9540</seealso>
        public bool Ohttp => GetParameter(SvcParameterKey.Ohttp) != null;

        /// <summary>
        /// Initializes a new instance of the <see cref="SvcbRecord"/> class.
        /// </summary>
        /// <param name="info">The information.</param>
        /// <param name="priority">The priority.</param>
        /// <param name="targetName">The target name.</param>
        /// <param name="parameters">The service parameters.</param>
        /// <exception cref="ArgumentNullException">If <paramref name="info"/>, <paramref name="targetName"/> or <paramref name="parameters"/> is null.</exception>
        public SvcbRecord(ResourceRecordInfo info, ushort priority, DnsString targetName, IReadOnlyList<SvcParameter> parameters)
            : base(info)
        {
            Priority = priority;
            TargetName = targetName ?? throw new ArgumentNullException(nameof(targetName));
            Parameters = parameters ?? throw new ArgumentNullException(nameof(parameters));
        }

        /// <summary>
        /// Gets the first parameter with the given <paramref name="key"/> or <c>null</c> if not present.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <returns>The parameter or <c>null</c>.</returns>
        public SvcParameter GetParameter(SvcParameterKey key)
        {
            return Parameters.FirstOrDefault(p => p.Key == key);
        }

        private protected override string RecordToString()
        {
            var result = string.Format(CultureInfo.InvariantCulture, "{0} {1}", Priority, TargetName);
            if (Parameters.Count == 0)
            {
                return result;
            }

            return result + " " + string.Join(" ", Parameters.Select(p => p.ToString()));
        }
    }
}
