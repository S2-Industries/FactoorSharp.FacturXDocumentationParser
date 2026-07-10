/*
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at
 *
 *   http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using FactoorSharp.FacturXDocumentationParser.Common;

namespace FactoorSharp.FacturXDocumentationParser.XRechnung3
{
    /// <summary>
    /// Generic XSD parser that extracts the element hierarchy and cardinalities
    /// from any W3C XML Schema set.
    /// </summary>
    /// <remarks>
    /// The parser supports both CII schemas with inline element declarations and UBL schemas that use
    /// global element references.
    /// </remarks>
    /// <example>
    /// <code>
    /// var parser = new XRechnungXsdParser();
    /// List&lt;SpecElement&gt; elements = parser.ParseCii("documentation/zugferd211en/Schema/EN16931");
    /// </code>
    /// </example>
    public class XRechnungXsdParser
    {
        private static readonly XNamespace _Xs = "http://www.w3.org/2001/XMLSchema";

        /// <summary>
        /// Options for parsing the EN16931 CII (Factur-X / ZUGFeRD) schema.
        /// </summary>
        public static readonly XsdParserOptions CiiOptions = new XsdParserOptions
        {
            RootXsdFileName = "FACTUR-X_EN16931.xsd",
            RootElementPrefix = "rsm",
            NamespacePrefixes = new Dictionary<string, string>
        {
            { "urn:un:unece:uncefact:data:standard:CrossIndustryInvoice:100", "rsm" },
            { "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100", "ram" },
            { "urn:un:unece:uncefact:data:standard:UnqualifiedDataType:100", "udt" },
            { "urn:un:unece:uncefact:data:standard:QualifiedDataType:100", "qdt" }
        }
        };

        /// <summary>
        /// Options for parsing the OASIS UBL 2.1 Invoice schema.
        /// </summary>
        public static readonly XsdParserOptions UblInvoiceOptions = new XsdParserOptions
        {
            RootXsdFileName = "UBL-Invoice-2.1.xsd",
            RootElementPrefix = "ubl",
            ExpandSharedTypesOnce = true,
            NamespacePrefixes = new Dictionary<string, string>
        {
            { "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2", "ubl" },
            { "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2", "cac" },
            { "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2", "cbc" },
            { "urn:oasis:names:specification:ubl:schema:xsd:QualifiedDataTypes-2", "qdt" },
            { "urn:oasis:names:specification:ubl:schema:xsd:UnqualifiedDataTypes-2", "udt" },
            { "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2", "ext" }
        }
        };

        /// <summary>
        /// Options for parsing the OASIS UBL 2.1 CreditNote schema.
        /// </summary>
        public static readonly XsdParserOptions UblCreditNoteOptions = new XsdParserOptions
        {
            RootXsdFileName = "UBL-CreditNote-2.1.xsd",
            RootElementPrefix = "cn",
            ExpandSharedTypesOnce = true,
            NamespacePrefixes = new Dictionary<string, string>
        {
            { "urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2", "cn" },
            { "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2", "cac" },
            { "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2", "cbc" },
            { "urn:oasis:names:specification:ubl:schema:xsd:QualifiedDataTypes-2", "qdt" },
            { "urn:oasis:names:specification:ubl:schema:xsd:UnqualifiedDataTypes-2", "udt" },
            { "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2", "ext" }
        }
        };

        private readonly Dictionary<string, XElement> _ComplexTypes = new Dictionary<string, XElement>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _TypeNamespace = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, XElement> _GlobalElements = new Dictionary<string, XElement>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _GlobalElementNamespace = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Parses the XSD files in the given directory using preconfigured CII options.
        /// </summary>
        /// <remarks>
        /// Use this overload for Factur-X or ZUGFeRD EN16931 schemas.
        /// </remarks>
        /// <param name="xsdDirectory">Directory containing the EN16931 CII XSD files.</param>
        /// <returns>A hierarchical list of schema elements rooted at the invoice document element.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="xsdDirectory"/> is empty.</exception>
        /// <exception cref="FileNotFoundException">Thrown when the configured root XSD file cannot be found.</exception>
        /// <example>
        /// <code>
        /// var parser = new XRechnungXsdParser();
        /// List&lt;SpecElement&gt; elements = parser.ParseCii("documentation/zugferd211en/Schema/EN16931");
        /// </code>
        /// </example>
        public List<Element> ParseCii(string xsdDirectory)
        {
            return Parse(xsdDirectory, CiiOptions);
        } // !ParseCii()

        /// <summary>
        /// Parses the XSD files in the given directory using preconfigured UBL 2.1 Invoice options.
        /// </summary>
        /// <remarks>
        /// Use this overload when the schema set contains <c>UBL-Invoice-2.1.xsd</c>.
        /// </remarks>
        /// <param name="xsdDirectory">Directory containing the OASIS UBL 2.1 Invoice XSD files.</param>
        /// <returns>A hierarchical list of schema elements rooted at the invoice document element.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="xsdDirectory"/> is empty.</exception>
        /// <exception cref="FileNotFoundException">Thrown when the configured root XSD file cannot be found.</exception>
        /// <example>
        /// <code>
        /// var parser = new XRechnungXsdParser();
        /// List&lt;SpecElement&gt; elements = parser.ParseUblInvoice("documentation/ubl/xsd/maindoc");
        /// </code>
        /// </example>
        public List<Element> ParseUblInvoice(string xsdDirectory)
        {
            return Parse(xsdDirectory, UblInvoiceOptions);
        } // !ParseUblInvoice()

        /// <summary>
        /// Parses the XSD files in the given directory using preconfigured UBL 2.1 CreditNote options.
        /// </summary>
        /// <remarks>
        /// Use this overload when the schema set contains <c>UBL-CreditNote-2.1.xsd</c>.
        /// </remarks>
        /// <param name="xsdDirectory">Directory containing the OASIS UBL 2.1 CreditNote XSD files.</param>
        /// <returns>A hierarchical list of schema elements rooted at the credit note document element.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="xsdDirectory"/> is empty.</exception>
        /// <exception cref="FileNotFoundException">Thrown when the configured root XSD file cannot be found.</exception>
        /// <example>
        /// <code>
        /// var parser = new XRechnungXsdParser();
        /// List&lt;SpecElement&gt; elements = parser.ParseUblCreditNote("documentation/ubl/xsd/maindoc");
        /// </code>
        /// </example>
        public List<Element> ParseUblCreditNote(string xsdDirectory)
        {
            return Parse(xsdDirectory, UblCreditNoteOptions);
        } // !ParseUblCreditNote()

        /// <summary>
        /// Parses the XSD files in the given directory using the supplied options.
        /// </summary>
        /// <remarks>
        /// This overload lets callers provide custom schema roots and namespace mappings.
        /// </remarks>
        /// <param name="xsdDirectory">Directory that contains the XSD files to parse.</param>
        /// <param name="options">Configuration describing the root XSD file and namespace mappings.</param>
        /// <returns>A hierarchical list of schema elements rooted at the configured document element.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="xsdDirectory"/> is empty.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <see langword="null"/>.</exception>
        /// <exception cref="FileNotFoundException">Thrown when the configured root XSD file cannot be found.</exception>
        /// <exception cref="InvalidOperationException">Thrown when a schema file cannot be loaded.</exception>
        /// <example>
        /// <code>
        /// var parser = new XRechnungXsdParser();
        /// List&lt;SpecElement&gt; elements = parser.Parse("documentation/schemas", XRechnungXsdParser.CiiOptions);
        /// </code>
        /// </example>
        public List<Element> Parse(string xsdDirectory, XsdParserOptions options)
        {
            if (string.IsNullOrWhiteSpace(xsdDirectory))
            {
                throw new ArgumentException("The XSD directory must not be empty.", nameof(xsdDirectory));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            _ComplexTypes.Clear();
            _TypeNamespace.Clear();
            _GlobalElements.Clear();
            _GlobalElementNamespace.Clear();

            string rootXsdPath = Path.Combine(xsdDirectory, options.RootXsdFileName);
            if (!File.Exists(rootXsdPath))
            {
                rootXsdPath = Directory
                    .EnumerateFiles(xsdDirectory, options.RootXsdFileName, SearchOption.AllDirectories)
                    .FirstOrDefault();

                if (string.IsNullOrEmpty(rootXsdPath))
                {
                    throw new FileNotFoundException(
                        $"Root XSD not found: '{options.RootXsdFileName}' was not found in '{xsdDirectory}' or any of its subdirectories.",
                        options.RootXsdFileName);
                }
            }

            LoadSchemas(xsdDirectory, rootXsdPath);

            XDocument rootXsd = XDocument.Load(rootXsdPath);
            XElement rootElementDeclaration = rootXsd.Root?.Elements(_Xs + "element").FirstOrDefault();
            if (rootElementDeclaration == null)
            {
                return new List<Element>();
            }

            string rootName = rootElementDeclaration.Attribute("name")?.Value ?? string.Empty;
            string rootTypeName = StripPrefix(rootElementDeclaration.Attribute("type")?.Value ?? string.Empty);
            string rootNamespacePrefix = options.RootElementPrefix;

            Element root = new Element
            {
                Name = $"{rootNamespacePrefix}:{rootName}",
                XPath = $"/{rootNamespacePrefix}:{rootName}",
                TypeName = rootTypeName,
                XsdCardinality = new Cardinality("1", "1")
            };

            ExpandHierarchy(root, rootTypeName, options);

            return new List<Element> { root };
        } // !Parse()

        private void LoadSchemas(string xsdDirectory, string rootXsdPath)
        {
            // Files already processed, keyed by absolute path, to avoid loading any schema twice
            // and to break import/include cycles.
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Queue<string> pending = new Queue<string>();

            void Enqueue(string path)
            {
                string full;
                try
                {
                    full = Path.GetFullPath(path);
                }
                catch (ArgumentException)
                {
                    return;
                }
                catch (NotSupportedException)
                {
                    return;
                }
                catch (PathTooLongException)
                {
                    return;
                }

                if (File.Exists(full) && seen.Add(full))
                {
                    pending.Enqueue(full);
                }
            }

            // Seed with the root schema and every schema co-located in the directory tree, then
            // transitively follow <xsd:import>/<xsd:include> references. The latter is essential
            // for schema sets such as UBL where the root in 'maindoc' imports siblings in
            // '../common', which a directory scan rooted at 'maindoc' would never reach.
            Enqueue(rootXsdPath);
            foreach (string xsdFile in Directory.GetFiles(xsdDirectory, "*.xsd", SearchOption.AllDirectories))
            {
                Enqueue(xsdFile);
            }

            while (pending.Count > 0)
            {
                string xsdFile = pending.Dequeue();
                XDocument document;

                try
                {
                    document = XDocument.Load(xsdFile);
                }
                catch (IOException ex)
                {
                    throw new InvalidOperationException($"Failed to load schema '{xsdFile}'.", ex);
                }
                catch (UnauthorizedAccessException ex)
                {
                    throw new InvalidOperationException($"Failed to load schema '{xsdFile}'.", ex);
                }
                catch (XmlException ex)
                {
                    throw new InvalidOperationException($"Failed to load schema '{xsdFile}'.", ex);
                }

                if (document.Root == null)
                {
                    continue;
                }

                string targetNamespace = document.Root.Attribute("targetNamespace")?.Value ?? string.Empty;

                foreach (XElement complexType in document.Root.Elements(_Xs + "complexType"))
                {
                    string name = complexType.Attribute("name")?.Value ?? string.Empty;
                    if (name.Length > 0 && !_ComplexTypes.ContainsKey(name))
                    {
                        _ComplexTypes[name] = complexType;
                        _TypeNamespace[name] = targetNamespace;
                    }
                }

                foreach (XElement element in document.Root.Elements(_Xs + "element"))
                {
                    string name = element.Attribute("name")?.Value ?? string.Empty;
                    if (name.Length > 0 && !_GlobalElements.ContainsKey(name))
                    {
                        _GlobalElements[name] = element;
                        _GlobalElementNamespace[name] = targetNamespace;
                    }
                }

                // Follow imported/included schemas, resolving relative locations against the
                // directory of the file that references them.
                string baseDirectory = Path.GetDirectoryName(xsdFile) ?? xsdDirectory;
                foreach (XElement reference in document.Root.Elements(_Xs + "import")
                    .Concat(document.Root.Elements(_Xs + "include")))
                {
                    string schemaLocation = reference.Attribute("schemaLocation")?.Value;
                    if (string.IsNullOrWhiteSpace(schemaLocation)
                        || schemaLocation.Contains("://"))
                    {
                        // Skip absolute URLs (e.g. w3.org xmldsig); only local files are resolvable.
                        continue;
                    }

                    Enqueue(Path.Combine(baseDirectory, schemaLocation));
                }
            }
        } // !LoadSchemas()

        /// <summary>
        /// Builds the element hierarchy below <paramref name="root"/> using a breadth-first
        /// traversal of the complex-type graph.
        /// </summary>
        /// <remarks>
        /// Breadth-first order guarantees that, when <see cref="XsdParserOptions.ExpandSharedTypesOnce"/>
        /// is enabled, each complex type is fully expanded at its <em>shallowest</em> occurrence
        /// (e.g. the top-level <c>cac:InvoiceLine</c>) rather than at some arbitrary deeply nested
        /// reference reached first by a depth-first walk.
        /// </remarks>
        private void ExpandHierarchy(Element root, string rootTypeName, XsdParserOptions options)
        {
            // Shared guard for ExpandSharedTypesOnce: a complex type is expanded only the first
            // (shallowest) time it is dequeued; later occurrences remain leaves.
            HashSet<string> globalVisited = new HashSet<string>(StringComparer.Ordinal);

            Queue<PendingExpansion> queue = new Queue<PendingExpansion>();
            queue.Enqueue(new PendingExpansion(root, rootTypeName, new HashSet<string>(StringComparer.Ordinal)));

            while (queue.Count > 0)
            {
                PendingExpansion current = queue.Dequeue();
                Element parent = current.Parent;
                string typeName = current.TypeName;

                if (string.IsNullOrEmpty(typeName) || !_ComplexTypes.TryGetValue(typeName, out XElement complexType))
                {
                    continue;
                }

                HashSet<string> childPathTypes;
                if (options.ExpandSharedTypesOnce)
                {
                    // Expand each complex type at most once across the whole document.
                    if (!globalVisited.Add(typeName))
                    {
                        continue;
                    }

                    childPathTypes = current.PathTypes;
                }
                else
                {
                    // Per-path cycle guard: stop when a type repeats along the current path.
                    if (current.PathTypes.Contains(typeName))
                    {
                        continue;
                    }

                    childPathTypes = new HashSet<string>(current.PathTypes, StringComparer.Ordinal) { typeName };
                }

                foreach (XElement elementDeclaration in CollectElementDeclarations(complexType))
                {
                    string childName;
                    string childTypeName;
                    string namespacePrefix;
                    // Fallback source for the CCTS documentation when the local element declaration
                    // (the 'ref') carries no annotation: the referenced global element declaration.
                    XElement annotationFallback = null;
                    int minOccurs = ParseOccurs(elementDeclaration.Attribute("minOccurs")?.Value, 1);
                    int maxOccurs = ParseOccurs(elementDeclaration.Attribute("maxOccurs")?.Value, 1);

                    string referencedElement = elementDeclaration.Attribute("ref")?.Value ?? string.Empty;
                    if (referencedElement.Length > 0)
                    {
                        string referencedLocalName = StripPrefix(referencedElement);
                        string referencedPrefix = GetPrefixFromQName(referencedElement);

                        if (!string.IsNullOrEmpty(referencedPrefix))
                        {
                            namespacePrefix = referencedPrefix;
                        }
                        else if (_GlobalElementNamespace.TryGetValue(referencedLocalName, out string elementNamespace)
                            && !string.IsNullOrEmpty(elementNamespace))
                        {
                            namespacePrefix = ResolvePrefix(elementNamespace, options);
                        }
                        else
                        {
                            namespacePrefix = options.RootElementPrefix;
                        }

                        childName = referencedLocalName;
                        childTypeName = string.Empty;

                        if (_GlobalElements.TryGetValue(referencedLocalName, out XElement globalElement))
                        {
                            string globalType = globalElement.Attribute("type")?.Value;
                            childTypeName = globalType == null ? string.Empty : StripPrefix(globalType);
                            annotationFallback = globalElement;
                        }
                    }
                    else
                    {
                        childName = elementDeclaration.Attribute("name")?.Value;
                        if (string.IsNullOrEmpty(childName))
                        {
                            continue;
                        }

                        string rawType = elementDeclaration.Attribute("type")?.Value;
                        childTypeName = rawType == null ? string.Empty : StripPrefix(rawType);

                        if (!string.IsNullOrEmpty(childTypeName)
                            && _TypeNamespace.TryGetValue(childTypeName, out string typeNamespace)
                            && !string.IsNullOrEmpty(typeNamespace))
                        {
                            namespacePrefix = ResolvePrefix(typeNamespace, options);
                        }
                        else
                        {
                            string parentTypeNamespace = _TypeNamespace.TryGetValue(typeName, out string parentNamespace)
                                ? parentNamespace
                                : string.Empty;
                            namespacePrefix = ResolvePrefix(parentTypeNamespace, options);
                        }
                    }

                    if (string.IsNullOrEmpty(childName))
                    {
                        continue;
                    }

                    string childXPath = string.Concat(parent.XPath, "/", namespacePrefix, ":", childName);

                    Element child = new Element
                    {
                        Name = $"{namespacePrefix}:{childName}",
                        XPath = childXPath,
                        TypeName = childTypeName ?? string.Empty,
                        XsdCardinality = new Cardinality(minOccurs.ToString(), maxOccurs.ToString())
                    };

                    ApplyCctsDocumentation(child, elementDeclaration, annotationFallback);

                    parent.Children.Add(child);

                    if (!string.IsNullOrEmpty(childTypeName))
                    {
                        queue.Enqueue(new PendingExpansion(child, childTypeName, childPathTypes));
                    }
                }
            }
        } // !ExpandHierarchy()

        /// <summary>
        /// A queued element whose children still have to be expanded from the given complex type.
        /// </summary>
        private sealed class PendingExpansion
        {
            public PendingExpansion(Element parent, string typeName, HashSet<string> pathTypes)
            {
                Parent = parent;
                TypeName = typeName;
                PathTypes = pathTypes;
            }

            /// <summary>The element whose children are produced from <see cref="TypeName"/>.</summary>
            public Element Parent { get; }

            /// <summary>The complex type that defines the children of <see cref="Parent"/>.</summary>
            public string TypeName { get; }

            /// <summary>
            /// The complex types already expanded along the path from the root to <see cref="Parent"/>.
            /// Used by the per-path cycle guard; ignored when expanding shared types only once.
            /// </summary>
            public HashSet<string> PathTypes { get; }
        } // !PendingExpansion

        /// <summary>
        /// Reads the CCTS documentation (<c>ccts:Definition</c> and <c>ccts:Cardinality</c>) from the
        /// <c>xsd:annotation/xsd:documentation</c> of an element declaration and stores it on the
        /// target element.
        /// </summary>
        /// <remarks>
        /// The annotation is looked up first on the local declaration (e.g. the <c>ref</c> inside a
        /// complex type) and, if absent there, on the referenced global element declaration. The
        /// CCTS elements are matched by their local name so the lookup is independent of the
        /// namespace prefix used in the schema.
        /// </remarks>
        private static void ApplyCctsDocumentation(Element target, XElement primary, XElement fallback)
        {
            string definition = null;
            string cardinality = null;

            foreach (XElement declaration in new[] { primary, fallback })
            {
                if (declaration == null)
                {
                    continue;
                }

                XElement annotation = declaration.Element(_Xs + "annotation");
                if (annotation == null)
                {
                    continue;
                }

                foreach (XElement documentation in annotation.Elements(_Xs + "documentation"))
                {
                    if (definition == null)
                    {
                        XElement definitionElement = documentation.Descendants()
                            .FirstOrDefault(e => e.Name.LocalName == "Definition");
                        if (definitionElement != null)
                        {
                            definition = definitionElement.Value;
                        }
                    }

                    if (cardinality == null)
                    {
                        XElement cardinalityElement = documentation.Descendants()
                            .FirstOrDefault(e => e.Name.LocalName == "Cardinality");
                        if (cardinalityElement != null)
                        {
                            cardinality = cardinalityElement.Value;
                        }
                    }
                }

                if (definition != null && cardinality != null)
                {
                    break;
                }
            }

            if (!string.IsNullOrWhiteSpace(definition))
            {
                target.Description = definition.Trim();
            }

            if (!string.IsNullOrWhiteSpace(cardinality))
            {
                Cardinality parsed = Cardinality.FromString(cardinality.Trim());
                if (parsed != null)
                {
                    target.XsdCardinality = parsed;
                }
            }
        } // !ApplyCctsDocumentation()

        private static IEnumerable<XElement> CollectElementDeclarations(XElement complexType)
        {
            XElement container = complexType.Elements(_Xs + "sequence").FirstOrDefault()
                ?? complexType.Elements(_Xs + "all").FirstOrDefault()
                ?? complexType.Elements(_Xs + "choice").FirstOrDefault();

            if (container == null)
            {
                XElement extension = complexType.Descendants(_Xs + "extension").FirstOrDefault();
                if (extension != null)
                {
                    container = extension.Elements(_Xs + "sequence").FirstOrDefault()
                        ?? extension.Elements(_Xs + "all").FirstOrDefault();
                }
            }

            if (container == null)
            {
                return Enumerable.Empty<XElement>();
            }

            List<XElement> result = new List<XElement>();
            foreach (XNode node in container.Nodes())
            {
                if (node is XElement child)
                {
                    string localName = child.Name.LocalName;
                    if (localName == "element")
                    {
                        result.Add(child);
                    }
                    else if (localName == "sequence" || localName == "all" || localName == "choice")
                    {
                        result.AddRange(child.Elements(_Xs + "element"));
                    }
                }
            }

            return result;
        } // !CollectElementDeclarations()

        private static string ResolvePrefix(string namespaceUri, XsdParserOptions options)
        {
            if (!string.IsNullOrEmpty(namespaceUri)
                && options.NamespacePrefixes.TryGetValue(namespaceUri, out string prefix))
            {
                return prefix;
            }

            return options.RootElementPrefix;
        } // !ResolvePrefix()

        private static string StripPrefix(string qualifiedName)
        {
            int colon = qualifiedName.IndexOf(':');
            return colon >= 0 ? qualifiedName.Substring(colon + 1) : qualifiedName;
        } // !StripPrefix()

        private static string GetPrefixFromQName(string qualifiedName)
        {
            int colon = qualifiedName.IndexOf(':');
            return colon >= 0 ? qualifiedName.Substring(0, colon) : string.Empty;
        } // !GetPrefixFromQName()

        private static int ParseOccurs(string value, int defaultValue)
        {
            if (string.IsNullOrEmpty(value))
            {
                return defaultValue;
            }

            if (value == "unbounded")
            {
                return -1;
            }

            return int.TryParse(value, out int result) ? result : defaultValue;
        } // !ParseOccurs()

        private static string BuildCardinality(int min, int max)
        {
            string maxValue = max == -1 ? "n" : max.ToString();
            return string.Concat(min.ToString(), "..", maxValue);
        } // !BuildCardinality()
    }

    /// <summary>
    /// Configuration options for <see cref="XRechnungXsdParser"/>.
    /// </summary>
    /// <remarks>
    /// These options define the root schema document and namespace prefix mapping used for XPath generation.
    /// </remarks>
    /// <example>
    /// <code>
    /// var options = new XsdParserOptions();
    /// options.RootXsdFileName = "UBL-Invoice-2.1.xsd";
    /// </code>
    /// </example>
    public class XsdParserOptions
    {
        /// <summary>
        /// File name of the root (main document) XSD within the schema directory.
        /// E.g., <c>FACTUR-X_EN16931.xsd</c> or <c>UBL-Invoice-2.1.xsd</c>.
        /// </summary>
        public string RootXsdFileName { get; set; } = string.Empty;

        /// <summary>
        /// Namespace prefix to use for the root element in XPath expressions.
        /// E.g., <c>rsm</c> for CII or <c>ubl</c> for UBL Invoice.
        /// </summary>
        public string RootElementPrefix { get; set; } = string.Empty;

        /// <summary>
        /// Maps namespace URIs to their conventional short prefixes.
        /// Used when deriving element XPaths from the schema.
        /// </summary>
        public Dictionary<string, string> NamespacePrefixes { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Controls how shared complex types are expanded into the element hierarchy.
        /// <para>
        /// <see langword="false"/> (default): every element occurrence is fully expanded; a complex
        /// type that is referenced from several parents is expanded once per parent. Cycles are
        /// still cut by a per-path guard. This produces the complete per-occurrence tree expected
        /// for shallow, tree-shaped schemas such as the EN16931 CII (Factur-X) profile.
        /// </para>
        /// <para>
        /// <see langword="true"/>: each complex type is expanded only once globally; later
        /// occurrences of the same type are emitted as leaves. This is required for highly
        /// interconnected and recursive schema sets such as OASIS UBL 2.1, where the per-occurrence
        /// expansion explodes combinatorially (millions of nodes) because shared aggregate
        /// components (<c>PartyType</c>, <c>AddressType</c>, <c>ItemType</c>, …) reference each
        /// other.
        /// </para>
        /// </summary>
        public bool ExpandSharedTypesOnce { get; set; }
    }
}
