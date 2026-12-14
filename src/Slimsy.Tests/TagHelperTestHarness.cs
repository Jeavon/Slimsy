using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

using Moq;

using Slimsy.Configuration;
using Slimsy.Services;

using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Media;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;

using TagHelper = Slimsy.Configuration.TagHelper;

namespace Slimsy.Tests
{
    /// <summary>
    /// Builds a SlimsyPictureTagHelper against faked Umbraco services so the rendered markup can be asserted
    /// </summary>
    internal static class TagHelperTestHarness
    {
        public const string MediaUrl = "/media/test/image.jpg";

        public static SlimsyOptions DefaultOptions(bool imageDimensions = false) => new()
        {
            Format = "jpg",
            BackgroundColor = "false",
            WidthStep = 160,
            MaxWidth = 960,
            MobileWidth = 320,
            TagHelper = new TagHelper
            {
                ImageDimensions = imageDimensions,
                DefaultPictureSources = new[]
                {
                    new PictureSource { Extension = "webp", Quality = 90 },
                    new PictureSource { Extension = "jpg", Quality = 70 },
                },
            },
        };

        /// <summary>
        /// Builds a media item with a 2000x1500 jpg and the supplied crops
        /// </summary>
        public static MediaWithCrops CreateMedia(params ImageCropperValue.ImageCropperCrop[] crops) => CreateMedia(null, crops);

        public static MediaWithCrops CreateMedia(ImageCropperValue.ImageCropperFocalPoint? focalPoint, params ImageCropperValue.ImageCropperCrop[] crops)
        {
            var cropperValue = new ImageCropperValue
            {
                Src = MediaUrl,
                Crops = crops,
                FocalPoint = focalPoint,
            };

            var contentType = new Mock<IPublishedContentType>();
            contentType.SetupGet(c => c.ItemType).Returns(PublishedItemType.Media);

            var content = new Mock<IPublishedContent>();
            content.SetupGet(c => c.ContentType).Returns(contentType.Object);
            content.SetupGet(c => c.Name).Returns("Test image");
            content.SetupGet(c => c.UpdateDate).Returns(new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            var properties = new Dictionary<string, object?>
            {
                [Constants.Conventions.Media.File] = cropperValue,
                [Constants.Conventions.Media.Extension] = "jpg",
                [Constants.Conventions.Media.Width] = 2000,
                [Constants.Conventions.Media.Height] = 1500,
            };

            var publishedProperties = new List<IPublishedProperty>();
            foreach (var (alias, value) in properties)
            {
                var property = new Mock<IPublishedProperty>();
                property.SetupGet(p => p.Alias).Returns(alias);
                property.Setup(p => p.HasValue(It.IsAny<string?>(), It.IsAny<string?>())).Returns(true);
                property.Setup(p => p.GetValue(It.IsAny<string?>(), It.IsAny<string?>())).Returns(value);
                property.Setup(p => p.GetSourceValue(It.IsAny<string?>(), It.IsAny<string?>())).Returns(value);
                content.Setup(c => c.GetProperty(alias)).Returns(property.Object);
                contentType.Setup(c => c.GetPropertyType(alias)).Returns(Mock.Of<IPublishedPropertyType>());
                publishedProperties.Add(property.Object);
            }

            content.SetupGet(c => c.Properties).Returns(publishedProperties);

            var fallback = new Mock<IPublishedValueFallback>();

            return new MediaWithCrops(content.Object, fallback.Object, new ImageCropperValue());
        }

        public static ImageCropperValue.ImageCropperCrop Crop(string alias, int width, int height) => new()
        {
            Alias = alias,
            Width = width,
            Height = height,
        };

        /// <summary>
        /// Renders the tag helper and returns the inner markup
        /// </summary>
        public static string Render(SlimsyPictureTagHelper tagHelper)
        {
            var output = new TagHelperOutput(
                "slimsy-picture",
                new TagHelperAttributeList(),
                (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

            var context = new TagHelperContext(
                new TagHelperAttributeList(),
                new Dictionary<object, object>(),
                Guid.NewGuid().ToString());

            tagHelper.Process(context, output);

            using var writer = new StringWriter();
            output.Content.WriteTo(writer, HtmlEncoder.Default);
            return writer.ToString();
        }

        public static SlimsyService CreateService(SlimsyOptions options) => CreateService(options, Mock.Of<IUmbracoContextAccessor>());

        public static SlimsyService CreateService(SlimsyOptions options, IUmbracoContextAccessor umbracoContextAccessor, RteBlockRenderingValueConverter? richTextConverter = null)
        {
            InstallUmbracoServices();

            return new SlimsyService(
                Mock.Of<IOptionsMonitor<SlimsyOptions>>(o => o.CurrentValue == options),
                umbracoContextAccessor,
                richTextConverter!);
        }

        /// <summary>
        /// A rich text value converter that passes the saved markup through unchanged: the intermediate value's markup is
        /// the source value, and the rendered value is the intermediate value's markup
        /// </summary>
        public static RteBlockRenderingValueConverter PassThroughRichTextConverter()
        {
            // Only the delivery API settings are used by the constructor, so the fullest constructor gets nulls for the rest
            var constructor = typeof(RteBlockRenderingValueConverter).GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
            var deliveryApiSettings = Mock.Of<IOptionsMonitor<DeliveryApiSettings>>(o => o.CurrentValue == new DeliveryApiSettings());
            var arguments = constructor.GetParameters()
                .Select(p => p.ParameterType == typeof(IOptionsMonitor<DeliveryApiSettings>) ? (object)deliveryApiSettings : null!)
                .ToArray();

            var converter = new Mock<RteBlockRenderingValueConverter>(arguments);
            converter
                .Setup(c => c.ConvertSourceToIntermediate(It.IsAny<IPublishedElement>(), It.IsAny<IPublishedPropertyType>(), It.IsAny<object?>(), It.IsAny<bool>()))
                .Returns((IPublishedElement _, IPublishedPropertyType _, object? source, bool _) => new RichTextEditorIntermediateValue { Markup = source as string ?? string.Empty, RichTextBlockModel = null });
            converter
                .Setup(c => c.ConvertIntermediateToObject(It.IsAny<IPublishedElement>(), It.IsAny<IPublishedPropertyType>(), It.IsAny<PropertyCacheLevel>(), It.IsAny<object?>(), It.IsAny<bool>()))
                .Returns((IPublishedElement _, IPublishedPropertyType _, PropertyCacheLevel _, object? intermediate, bool _) => new HtmlEncodedString(((IRichTextEditorIntermediateValue)intermediate!).Markup));
            return converter.Object;
        }

        /// <summary>
        /// An element with a rich text property whose saved value is the supplied markup
        /// </summary>
        public static IPublishedElement ElementWithRichText(string propertyAlias, string markup)
        {
            var property = new Mock<IPublishedProperty>();
            property.Setup(p => p.GetSourceValue(It.IsAny<string?>(), It.IsAny<string?>())).Returns(markup);
            property.SetupGet(p => p.PropertyType).Returns(Mock.Of<IPublishedPropertyType>());

            var element = new Mock<IPublishedElement>();
            element.Setup(e => e.GetProperty(propertyAlias)).Returns(property.Object);
            return element.Object;
        }

        /// <summary>
        /// An Umbraco context whose media cache has the supplied media item under the supplied key
        /// </summary>
        public static IUmbracoContextAccessor UmbracoContextWithMedia(Guid key, IPublishedContent media)
        {
            var mediaCache = new Mock<IPublishedMediaCache>();
            mediaCache.Setup(c => c.GetById(key)).Returns(media);

            var umbracoContext = new Mock<IUmbracoContext>();
            umbracoContext.SetupGet(c => c.Media).Returns(mediaCache.Object);

            var context = umbracoContext.Object;
            var accessor = new Mock<IUmbracoContextAccessor>();
            accessor.Setup(a => a.TryGetUmbracoContext(out context)).Returns(true);
            return accessor.Object;
        }

        public static SlimsyPictureTagHelper CreateTagHelper(SlimsyOptions options)
        {
            var optionsMonitor = Mock.Of<IOptionsMonitor<SlimsyOptions>>(o => o.CurrentValue == options);

            return new SlimsyPictureTagHelper(CreateService(options), optionsMonitor);
        }

        private static void InstallUmbracoServices()
        {
            var urlProvider = new Mock<IPublishedUrlProvider>();
            urlProvider
                .Setup(p => p.GetMediaUrl(It.IsAny<IPublishedContent>(), It.IsAny<UrlMode>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<Uri?>()))
                .Returns(MediaUrl);

            StaticServiceProvider.Instance = new MockingServiceProvider(new Dictionary<Type, object>
            {
                [typeof(IImageUrlGenerator)] = new FakeImageUrlGenerator(),
                [typeof(IPublishedUrlProvider)] = urlProvider.Object,
            });
        }
    }

    /// <summary>
    /// Umbraco's static extension classes resolve a long list of services in their static initializers,
    /// anything not explicitly registered here is satisfied with a loose mock
    /// </summary>
    internal sealed class MockingServiceProvider : IServiceProvider
    {
        private readonly Dictionary<Type, object> _registered;

        public MockingServiceProvider(Dictionary<Type, object> registered) => _registered = registered;

        public object? GetService(Type serviceType)
        {
            if (_registered.TryGetValue(serviceType, out var instance))
            {
                return instance;
            }

            if (!serviceType.IsInterface)
            {
                return null;
            }

            var mock = (Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(serviceType))!;
            return mock.Object;
        }
    }

    /// <summary>
    /// Emits predictable urls, e.g. /media/test/image.jpg?width=180&amp;height=135&amp;format=webp
    /// </summary>
    internal sealed class FakeImageUrlGenerator : IImageUrlGenerator
    {
        public IEnumerable<string> SupportedImageFileTypes => new[] { "jpg", "png", "webp" };

        public string? GetImageUrl(ImageUrlGenerationOptions? options)
        {
            if (options == null)
            {
                return null;
            }

            // mirrors Umbraco's ImageSharp generator: options are written first (rmode, ranchor, rxy) and then
            // further options are added, a key present in both throws just like the real one does
            var parts = new List<KeyValuePair<string, string>>();
            void Add(string key, string value)
            {
                if (parts.Any(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase)))
                {
                    throw new ArgumentException($"An item with the same key has already been added. Key: {key}");
                }

                parts.Add(new KeyValuePair<string, string>(key, value));
            }

            if (options.Width != null) Add("width", options.Width.ToString()!);
            if (options.Height != null) Add("height", options.Height.ToString()!);
            if (options.Quality != null) Add("quality", options.Quality.ToString()!);
            if (options.ImageCropMode != null) Add("rmode", options.ImageCropMode.Value.ToString().ToLowerInvariant());
            if (options.ImageCropAnchor != null) Add("ranchor", options.ImageCropAnchor.Value.ToString().ToLowerInvariant());
            if (options.FocalPoint != null) Add("rxy", FormattableString.Invariant($"{options.FocalPoint.Left},{options.FocalPoint.Top}"));
            if (!string.IsNullOrEmpty(options.FurtherOptions))
            {
                foreach (var pair in options.FurtherOptions.TrimStart('&').Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    var eq = pair.IndexOf('=');
                    Add(eq >= 0 ? pair[..eq] : pair, eq >= 0 ? pair[(eq + 1)..] : string.Empty);
                }
            }

            return options.ImageUrl + (parts.Count > 0 ? "?" + string.Join("&", parts.Select(p => p.Value.Length > 0 ? $"{p.Key}={p.Value}" : p.Key)) : string.Empty);
        }
    }
}
