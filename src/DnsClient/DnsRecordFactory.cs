// Copyright 2024 Michael Conrad.
// Licensed under the Apache License, Version 2.0.
// See LICENSE file for details.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DnsClient.Internal;
using DnsClient.Protocol;
using DnsClient.Protocol.Options;

namespace DnsClient
{
    internal class DnsRecordFactory
    {
        private readonly DnsDatagramReader _reader;

        public DnsRecordFactory(DnsDatagramReader reader)
        {
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        }

        /*
        0  1  2  3  4  5  6  7  8  9  0  1  2  3  4  5
        +--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+
        |                                               |
        /                                               /
        /                      NAME                     /
        |                                               |
        +--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+
        |                      TYPE                     |
        +--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+
        |                     CLASS                     |
        +--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+
        |                      TTL                      |
        |                                               |
        +--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+
        |                   RDLENGTH                    |
        +--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--|
        /                     RDATA                     /
        /                                               /
        +--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+
         * */

        public ResourceRecordInfo ReadRecordInfo()
        {
            return new ResourceRecordInfo(
                _reader.ReadQuestionQueryString(),                      // name
                (ResourceRecordType)_reader.ReadUInt16NetworkOrder(),   // type
                (QueryClass)_reader.ReadUInt16NetworkOrder(),           // class
                (int)_reader.ReadUInt32NetworkOrder(),                  // TTL - 32bit!!
                _reader.ReadUInt16NetworkOrder());                      // RDLength
        }

        public DnsResourceRecord GetRecord(ResourceRecordInfo info)
        {
            if (info == null)
            {
                throw new ArgumentNullException(nameof(info));
            }

            var oldIndex = _reader.Index;
            DnsResourceRecord result;

            switch (info.RecordType)
            {
                case ResourceRecordType.A:
                    result = new ARecord(info, _reader.ReadIPAddress());
                    break;

                case ResourceRecordType.NS:
                    result = new NsRecord(info, _reader.ReadDnsName());
                    break;

                case ResourceRecordType.CNAME:
                    result = new CNameRecord(info, _reader.ReadDnsName());
                    break;

                case ResourceRecordType.SOA:
                    result = ResolveSoaRecord(info);
                    break;

                case ResourceRecordType.MB:
                    result = new MbRecord(info, _reader.ReadDnsName());
                    break;

                case ResourceRecordType.MG:
                    result = new MgRecord(info, _reader.ReadDnsName());
                    break;

                case ResourceRecordType.MR:
                    result = new MrRecord(info, _reader.ReadDnsName());
                    break;

                case ResourceRecordType.NULL:
                    result = new NullRecord(info, _reader.ReadBytes(info.RawDataLength).ToArray());
                    break;

                case ResourceRecordType.WKS:
                    result = ResolveWksRecord(info);
                    break;

                case ResourceRecordType.PTR:
                    result = new PtrRecord(info, _reader.ReadDnsName());
                    break;

                case ResourceRecordType.HINFO:
                    result = new HInfoRecord(info, _reader.ReadStringWithLengthPrefix(), _reader.ReadStringWithLengthPrefix());
                    break;

                case ResourceRecordType.MINFO:
                    result = new MInfoRecord(info, _reader.ReadDnsName(), _reader.ReadDnsName());
                    break;

                case ResourceRecordType.MX:
                    result = ResolveMXRecord(info);
                    break;

                case ResourceRecordType.TXT:
                    result = ResolveTxtRecord(info);
                    break;

                case ResourceRecordType.RP:
                    result = new RpRecord(info, _reader.ReadDnsName(), _reader.ReadDnsName());
                    break;

                case ResourceRecordType.AFSDB: // 18
                    result = new AfsDbRecord(info, (AfsType)_reader.ReadUInt16NetworkOrder(), _reader.ReadDnsName());
                    break;

                case ResourceRecordType.AAAA: // 28
                    result = new AaaaRecord(info, _reader.ReadIPv6Address());
                    break;

                case ResourceRecordType.SRV: // 33
                    result = ResolveSrvRecord(info);
                    break;

                case ResourceRecordType.NAPTR:
                    result = ResolveNaptrRecord(info);
                    break;

                case ResourceRecordType.CERT: // 37
                    result = ResolveCertRecord(info);
                    break;

                case ResourceRecordType.OPT: // 41
                    result = ResolveOptRecord(info);
                    break;

                case ResourceRecordType.DS: // 43
                    result = ResolveDsRecord(info);
                    break;

                case ResourceRecordType.SSHFP: // 44
                    result = ResolveSshfpRecord(info);
                    break;

                case ResourceRecordType.RRSIG: // 46
                    result = ResolveRRSigRecord(info);
                    break;

                case ResourceRecordType.NSEC: // 47
                    result = ResolveNSecRecord(info);
                    break;

                case ResourceRecordType.DNSKEY: // 48
                    result = ResolveDnsKeyRecord(info);
                    break;

                case ResourceRecordType.NSEC3: // 50
                    result = ResolveNSec3Record(info);
                    break;

                case ResourceRecordType.NSEC3PARAM: // 51
                    result = ResolveNSec3ParamRecord(info);
                    break;

                case ResourceRecordType.TLSA: // 52
                    result = ResolveTlsaRecord(info);
                    break;

                case ResourceRecordType.CDS: //59
                    result = ResolveCdsRecord(info);
                    break;

                case ResourceRecordType.CDNS: //60
                    result = ResolveCdnsKeyRecord(info);
                    break;

                case ResourceRecordType.SVCB: // 64
                case ResourceRecordType.HTTPS: // 65
                    result = ResolveServiceBindingRecord(info);
                    break;

                case ResourceRecordType.SPF: // 99
                    result = ResolveTxtRecord(info);
                    break;

                case ResourceRecordType.URI: // 256
                    result = ResolveUriRecord(info);
                    break;

                case ResourceRecordType.CAA: // 257
                    result = ResolveCaaRecord(info);
                    break;

                default:
                    result = new UnknownRecord(info, _reader.ReadBytes(info.RawDataLength).ToArray());
                    break;
            }

            // sanity check
            _reader.SanitizeResult(oldIndex + info.RawDataLength, info.RawDataLength);

            return result;
        }

        private SoaRecord ResolveSoaRecord(ResourceRecordInfo info)
        {
            var mName = _reader.ReadDnsName();
            var rName = _reader.ReadDnsName();
            var serial = _reader.ReadUInt32NetworkOrder();
            var refresh = _reader.ReadUInt32NetworkOrder();
            var retry = _reader.ReadUInt32NetworkOrder();
            var expire = _reader.ReadUInt32NetworkOrder();
            var minimum = _reader.ReadUInt32NetworkOrder();

            return new SoaRecord(info, mName, rName, serial, refresh, retry, expire, minimum);
        }

        private WksRecord ResolveWksRecord(ResourceRecordInfo info)
        {
            var address = _reader.ReadIPAddress();
            var protocol = _reader.ReadByte();
            var bitmap = _reader.ReadBytes(info.RawDataLength - 5);

            return new WksRecord(info, address, protocol, bitmap.ToArray());
        }

        private MxRecord ResolveMXRecord(ResourceRecordInfo info)
        {
            var preference = _reader.ReadUInt16NetworkOrder();
            var domain = _reader.ReadDnsName();

            return new MxRecord(info, preference, domain);
        }

        private TxtRecord ResolveTxtRecord(ResourceRecordInfo info)
        {
            int pos = _reader.Index;

            var values = new List<string>();
            var utf8Values = new List<string>();
            while ((_reader.Index - pos) < info.RawDataLength)
            {
                var length = _reader.ReadByte();
                var bytes = _reader.ReadBytes(length);
                var utf = DnsDatagramReader.ReadUTF8String(bytes);
                var escaped = DnsDatagramReader.ParseString(bytes.ToArray());
                values.Add(escaped);
                utf8Values.Add(utf);
            }

            return new TxtRecord(info, values.ToArray(), utf8Values.ToArray());
        }

        private SrvRecord ResolveSrvRecord(ResourceRecordInfo info)
        {
            var priority = _reader.ReadUInt16NetworkOrder();
            var weight = _reader.ReadUInt16NetworkOrder();
            var port = _reader.ReadUInt16NetworkOrder();
            var target = _reader.ReadDnsName();

            return new SrvRecord(info, priority, weight, port, target);
        }

        private NAPtrRecord ResolveNaptrRecord(ResourceRecordInfo info)
        {
            var order = _reader.ReadUInt16NetworkOrder();
            var preference = _reader.ReadUInt16NetworkOrder();
            var flags = _reader.ReadStringWithLengthPrefix();
            var services = _reader.ReadStringWithLengthPrefix();
            var regexp = _reader.ReadStringWithLengthPrefix();
            var replacement = _reader.ReadDnsName();

            return new NAPtrRecord(info, order, preference, flags, services, regexp, replacement);
        }

        private CertRecord ResolveCertRecord(ResourceRecordInfo info)
        {
            var startIndex = _reader.Index;
            var certType = _reader.ReadUInt16NetworkOrder();
            var keyTag = _reader.ReadUInt16NetworkOrder();
            var algorithm = _reader.ReadByte();
            var publicKey = _reader.ReadBytesToEnd(startIndex, info.RawDataLength).ToArray();

            return new CertRecord(info, certType, keyTag, algorithm, publicKey);
        }

        private OptRecord ResolveOptRecord(ResourceRecordInfo info)
        {
            // Consume bytes in case the OPT record has any.
            var bytes = _reader.ReadBytes(info.RawDataLength).ToArray();
            return new OptRecord((int)info.RecordClass, ttlFlag: info.InitialTimeToLive, length: info.RawDataLength, data: bytes);
        }

        private DsRecord ResolveDsRecord(ResourceRecordInfo info)
        {
            var startIndex = _reader.Index;
            var keyTag = _reader.ReadUInt16NetworkOrder();
            var algorithm = _reader.ReadByte();
            var digestType = _reader.ReadByte();
            var digest = _reader.ReadBytesToEnd(startIndex, info.RawDataLength).ToArray();
            return new DsRecord(info, keyTag, algorithm, digestType, digest);
        }

        private SshfpRecord ResolveSshfpRecord(ResourceRecordInfo info)
        {
            var algorithm = (SshfpAlgorithm)_reader.ReadByte();
            var fingerprintType = (SshfpFingerprintType)_reader.ReadByte();
            var fingerprint = _reader.ReadBytes(info.RawDataLength - 2).ToArray();
            var fingerprintHexString = string.Join(string.Empty, fingerprint.Select(b => b.ToString("X2", CultureInfo.InvariantCulture)));
            return new SshfpRecord(info, algorithm, fingerprintType, fingerprintHexString);
        }

        private RRSigRecord ResolveRRSigRecord(ResourceRecordInfo info)
        {
            var startIndex = _reader.Index;
            var type = _reader.ReadUInt16NetworkOrder();
            var algorithmNumber = _reader.ReadByte();
            var labels = _reader.ReadByte();
            var originalTtl = _reader.ReadUInt32NetworkOrder();
            var signatureExpiration = _reader.ReadUInt32NetworkOrder();
            var signatureInception = _reader.ReadUInt32NetworkOrder();
            var keyTag = _reader.ReadUInt16NetworkOrder();
            var signersName = _reader.ReadDnsName();
            var signature = _reader.ReadBytesToEnd(startIndex, info.RawDataLength).ToArray();
            return new RRSigRecord(info, type, algorithmNumber, labels, originalTtl, signatureExpiration, signatureInception, keyTag, signersName, signature);
        }

        private NSecRecord ResolveNSecRecord(ResourceRecordInfo info)
        {
            var startIndex = _reader.Index;
            var nextName = _reader.ReadDnsName();
            var bitMaps = _reader.ReadBytesToEnd(startIndex, info.RawDataLength).ToArray();
            return new NSecRecord(info, nextName, bitMaps);
        }

        private NSec3Record ResolveNSec3Record(ResourceRecordInfo info)
        {
            var startIndex = _reader.Index;
            var hashAlgorithm = _reader.ReadByte();
            var flags = _reader.ReadByte();
            var iterations = _reader.ReadUInt16NetworkOrder();
            var saltLength = _reader.ReadByte();
            var salt = _reader.ReadBytes(saltLength).ToArray();
            var nextOwnerLength = _reader.ReadByte();
            var nextOwnersName = _reader.ReadBytes(nextOwnerLength).ToArray();
            var bitMaps = _reader.ReadBytesToEnd(startIndex, info.RawDataLength).ToArray();
            return new NSec3Record(info, hashAlgorithm, flags, iterations, salt, nextOwnersName, bitMaps);
        }

        private NSec3ParamRecord ResolveNSec3ParamRecord(ResourceRecordInfo info)
        {
            var hashAlgorithm = _reader.ReadByte();
            var flags = _reader.ReadByte();
            var iterations = _reader.ReadUInt16NetworkOrder();
            var saltLength = _reader.ReadByte();
            var salt = _reader.ReadBytes(saltLength).ToArray();
            return new NSec3ParamRecord(info, hashAlgorithm, flags, iterations, salt);
        }

        private DnsKeyRecord ResolveDnsKeyRecord(ResourceRecordInfo info)
        {
            var startIndex = _reader.Index;
            int flags = _reader.ReadUInt16NetworkOrder();
            var protocol = _reader.ReadByte();
            var algorithm = _reader.ReadByte();
            var publicKey = _reader.ReadBytesToEnd(startIndex, info.RawDataLength).ToArray();
            return new DnsKeyRecord(info, flags, protocol, algorithm, publicKey);
        }

        private TlsaRecord ResolveTlsaRecord(ResourceRecordInfo info)
        {
            var startIndex = _reader.Index;
            var certificateUsage = _reader.ReadByte();
            var selector = _reader.ReadByte();
            var matchingType = _reader.ReadByte();
            var certificateAssociationData = _reader.ReadBytesToEnd(startIndex, info.RawDataLength).ToArray();
            return new TlsaRecord(info, certificateUsage, selector, matchingType, certificateAssociationData);
        }

        private CdsRecord ResolveCdsRecord(ResourceRecordInfo info)
        {
            var startIndex = _reader.Index;
            var keyTag = _reader.ReadUInt16NetworkOrder();
            var algorithm = _reader.ReadByte();
            var digestType = _reader.ReadByte();
            var digest = _reader.ReadBytesToEnd(startIndex, info.RawDataLength).ToArray();
            return new CdsRecord(info, keyTag, algorithm, digestType, digest);
        }

        private CdnsKeyRecord ResolveCdnsKeyRecord(ResourceRecordInfo info)
        {
            var startIndex = _reader.Index;
            int flags = _reader.ReadUInt16NetworkOrder();
            var protocol = _reader.ReadByte();
            var algorithm = _reader.ReadByte();
            var publicKey = _reader.ReadBytesToEnd(startIndex, info.RawDataLength).ToArray();
            return new CdnsKeyRecord(info, flags, protocol, algorithm, publicKey);
        }

        // SVCB and HTTPS share the same wire format, see https://www.rfc-editor.org/rfc/rfc9460#section-2.2
        // Clients MUST consider an RR malformed if:
        // * the end of the RDATA occurs within a SvcParam.
        // * SvcParamKeys are not in strictly increasing numeric order.
        // * the SvcParamValue for an SvcParamKey does not have the expected format.
        // If any RRs are malformed, the client MUST reject the entire RRSet and fall back to non-SVCB connection establishment.
        // A malformed record is returned as UnknownRecord so that the rest of the response can still be used.
        // Other records of the same RRSet are not changed, rejecting the RRSet is up to the caller.
        private DnsResourceRecord ResolveServiceBindingRecord(ResourceRecordInfo info)
        {
            var rawData = _reader.PeekBytes(info.RawDataLength);
            var endIndex = _reader.Index + info.RawDataLength;

            // 2 bytes priority and at least 1 byte for the root label.
            if (info.RawDataLength < 3)
            {
                return CreateMalformedServiceBindingRecord(info, rawData, endIndex, "the record data is too short");
            }

            var priority = _reader.ReadUInt16NetworkOrder();
            var targetName = _reader.ReadDnsName();

            var parameters = new List<SvcParameter>();
            int previousKey = -1;
            while (_reader.Index < endIndex)
            {
                if (endIndex - _reader.Index < 4)
                {
                    return CreateMalformedServiceBindingRecord(info, rawData, endIndex, "the end of the record data occurs within a SvcParam");
                }

                var key = _reader.ReadUInt16NetworkOrder();
                var length = _reader.ReadUInt16NetworkOrder();
                var keyName = SvcParameter.GetKeyName((SvcParameterKey)key);

                if (key <= previousKey)
                {
                    return CreateMalformedServiceBindingRecord(info, rawData, endIndex, $"SvcParam '{keyName}' is not in strictly increasing order");
                }

                if (_reader.Index + length > endIndex)
                {
                    return CreateMalformedServiceBindingRecord(info, rawData, endIndex, $"the value length {length} of SvcParam '{keyName}' exceeds the record data");
                }

                var parameter = new SvcParameter((SvcParameterKey)key, _reader.ReadBytes(length).ToArray());
                if (!parameter.HasValidValue())
                {
                    return CreateMalformedServiceBindingRecord(info, rawData, endIndex, $"the value of SvcParam '{keyName}' does not have the expected format");
                }

                parameters.Add(parameter);
                previousKey = key;
            }

            return info.RecordType == ResourceRecordType.HTTPS
                ? new HttpsRecord(info, priority, targetName, parameters)
                : new SvcbRecord(info, priority, targetName, parameters);
        }

        private UnknownRecord CreateMalformedServiceBindingRecord(ResourceRecordInfo info, ArraySegment<byte> rawData, int endIndex, string reason)
        {
            Logging.LoggerFactory?.CreateLogger(typeof(DnsRecordFactory).FullName)?.LogDebug(
                "Malformed {0} record for {1}, {2}. Returning the record as UnknownRecord.",
                info.RecordType,
                info.DomainName,
                reason);

            // Skip the remaining record data, the reader index never exceeds endIndex here.
            _reader.Advance(endIndex - _reader.Index);
            return new UnknownRecord(info, rawData.ToArray());
        }

        private UriRecord ResolveUriRecord(ResourceRecordInfo info)
        {
            var prio = _reader.ReadUInt16NetworkOrder();
            var weight = _reader.ReadUInt16NetworkOrder();
            var target = _reader.ReadString(info.RawDataLength - 4);
            return new UriRecord(info, prio, weight, target);
        }

        private CaaRecord ResolveCaaRecord(ResourceRecordInfo info)
        {
            var flag = _reader.ReadByte();
            var tag = _reader.ReadStringWithLengthPrefix();
            var stringValue = DnsDatagramReader.ParseString(_reader.ReadBytes(info.RawDataLength - 2 - tag.Length).ToArray());
            return new CaaRecord(info, flag, tag, stringValue);
        }
    }
}
