// Copyright 2024 Michael Conrad.
// Licensed under the Apache License, Version 2.0.
// See LICENSE file for details.

using System;

namespace DnsClient.Protocol
{
    /// <summary>
    /// The registered keys of a <see cref="SvcParameter"/> used by <see cref="SvcbRecord"/> and <see cref="HttpsRecord"/>.
    /// <para>
    /// Keys which are not defined here can still be parsed and are presented as <c>keyNNNNN</c>.
    /// </para>
    /// </summary>
    /// <seealso href="https://www.rfc-editor.org/rfc/rfc9460#section-14.3.2">RFC 9460</seealso>
    /// <seealso href="https://www.iana.org/assignments/dns-svcb/dns-svcb.xhtml">IANA Service Parameter Keys (SvcParamKeys)</seealso>
    [CLSCompliant(false)]
    public enum SvcParameterKey : ushort
    {
        /// <summary>
        /// Mandatory keys in this RR.
        /// </summary>
        /// <seealso href="https://www.rfc-editor.org/rfc/rfc9460#section-8">RFC 9460</seealso>
        Mandatory = 0,

        /// <summary>
        /// Additional supported protocols (ALPN identifiers).
        /// </summary>
        /// <seealso href="https://www.rfc-editor.org/rfc/rfc9460#section-7.1">RFC 9460</seealso>
        Alpn = 1,

        /// <summary>
        /// No support for default protocol.
        /// </summary>
        /// <seealso href="https://www.rfc-editor.org/rfc/rfc9460#section-7.1">RFC 9460</seealso>
        NoDefaultAlpn = 2,

        /// <summary>
        /// Port for alternative endpoint.
        /// </summary>
        /// <seealso href="https://www.rfc-editor.org/rfc/rfc9460#section-7.2">RFC 9460</seealso>
        Port = 3,

        /// <summary>
        /// IPv4 address hints.
        /// </summary>
        /// <seealso href="https://www.rfc-editor.org/rfc/rfc9460#section-7.3">RFC 9460</seealso>
        IPv4Hint = 4,

        /// <summary>
        /// Encrypted ClientHello (ECH) configuration (ECHConfigList).
        /// </summary>
        /// <seealso href="https://www.rfc-editor.org/rfc/rfc9460#section-14.3.2">RFC 9460</seealso>
        Ech = 5,

        /// <summary>
        /// IPv6 address hints.
        /// </summary>
        /// <seealso href="https://www.rfc-editor.org/rfc/rfc9460#section-7.3">RFC 9460</seealso>
        IPv6Hint = 6,

        /// <summary>
        /// DNS over HTTPS path template.
        /// </summary>
        /// <seealso href="https://www.rfc-editor.org/rfc/rfc9461#section-5">RFC 9461</seealso>
        DohPath = 7,

        /// <summary>
        /// Denotes that a service operates an Oblivious HTTP target.
        /// </summary>
        /// <seealso href="https://www.rfc-editor.org/rfc/rfc9540#section-4">RFC 9540</seealso>
        Ohttp = 8,
    }
}
