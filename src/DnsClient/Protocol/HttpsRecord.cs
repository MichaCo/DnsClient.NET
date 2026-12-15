// Copyright 2024 Michael Conrad.
// Licensed under the Apache License, Version 2.0.
// See LICENSE file for details.

using System;
using System.Collections.Generic;

namespace DnsClient.Protocol
{
    /// <summary>
    /// A <see cref="DnsResourceRecord"/> representing an HTTPS service binding record.
    /// <para>
    /// The HTTPS record is the SVCB-compatible RR type specific to the "https" and "http" schemes.
    /// The wire and presentation format is identical to <see cref="SvcbRecord"/>.
    /// </para>
    /// </summary>
    /// <seealso href="https://www.rfc-editor.org/rfc/rfc9460#section-9">RFC 9460</seealso>
    [CLSCompliant(false)]
    public class HttpsRecord : SvcbRecord
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="HttpsRecord"/> class. The record is identical to <see cref="SvcbRecord"/>.
        /// </summary>
        /// <param name="info">The information.</param>
        /// <param name="priority">The priority.</param>
        /// <param name="targetName">The target name.</param>
        /// <param name="parameters">The service parameters.</param>
        /// <exception cref="ArgumentNullException">If <paramref name="info"/>, <paramref name="targetName"/> or <paramref name="parameters"/> is null.</exception>
        public HttpsRecord(ResourceRecordInfo info, ushort priority, DnsString targetName, IReadOnlyList<SvcParameter> parameters)
            : base(info, priority, targetName, parameters)
        {
        }
    }
}
