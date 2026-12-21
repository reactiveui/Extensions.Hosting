// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace ReactiveUI.Hosting.Extensions.Logging.Log4Net.Extensions;

/// <summary>Class with XmlDocument and XDocument extensions.</summary>
internal static class DocumentExtensions
{
    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="document">The receiver instance.</param>
    extension(XDocument document)
    {
        /// <summary>Converts a XDocument object into XmlDocument.</summary>
        /// <returns>The XDocument converted to XmlDocument.</returns>
        internal XmlDocument ToXmlDocument()
        {
            using var memoryStream = new MemoryStream();
            document.Save(memoryStream, SaveOptions.DisableFormatting);
            _ = memoryStream.Seek(0, SeekOrigin.Begin);

            // Whitespace-only text is data when an override sets it; the default drops it on load.
            var xmlDocument = new XmlDocument { XmlResolver = null, PreserveWhitespace = true, };
            using var reader = XmlReader.Create(memoryStream, CreateSecureXmlReaderSettings());
            xmlDocument.Load(reader);
            return xmlDocument;
        }
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="xmlDocument">The receiver instance.</param>
    extension(XmlDocument xmlDocument)
    {
        /// <summary>Converts a XmlDocument object into xDocument.</summary>
        /// <returns>The XmlDocument converted to XDocument.</returns>
        internal XDocument ToXDocument()
        {
            using var memoryStream = new MemoryStream();
            xmlDocument.Save(memoryStream);
            _ = memoryStream.Seek(0, SeekOrigin.Begin);

            // The indentation XmlDocument.Save writes is dropped here so ToXmlDocument can keep real whitespace-only text.
            var settings = CreateSecureXmlReaderSettings();
            settings.IgnoreWhitespace = true;
            using var reader = XmlReader.Create(memoryStream, settings);
            return XDocument.Load(reader);
        }
    }

    /// <summary>Creates XML reader settings that prevent DTD processing.</summary>
    /// <returns>The secure XML reader settings.</returns>
    private static XmlReaderSettings CreateSecureXmlReaderSettings() =>
        new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, };
}
