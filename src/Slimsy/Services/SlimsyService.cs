namespace Slimsy.Services
{
    using System;
    using System.Collections.Generic;
    using System.Collections.Specialized;
    using System.Linq;
    using System.Text;
    using System.Web;

    using Microsoft.AspNetCore.Html;
    using Microsoft.Extensions.Options;

    using HtmlAgilityPack;

    using Umbraco.Cms.Core;
    using Umbraco.Cms.Core.Strings;
    using Umbraco.Cms.Core.Models;
    using Umbraco.Cms.Core.Models.PublishedContent;
    using Umbraco.Cms.Core.PropertyEditors;
    using Umbraco.Cms.Core.Web;
    using Umbraco.Extensions;
    using Umbraco.Cms.Core.Models.Blocks;
    using Umbraco.Cms.Core.PropertyEditors.ValueConverters;

    using Slimsy.Models;
    using Slimsy.Configuration;
    using Slimsy.Extensions;

    public class SlimsyService
    {
        private readonly SlimsyOptions _slimsyOptions;
        private readonly IUmbracoContextAccessor _umbracoContextAccessor;
        private static readonly HtmlString EmptyHtmlString = new HtmlString(string.Empty);
        private readonly RteBlockRenderingValueConverter _rteBlockRenderingValueConverter;

        public SlimsyService(IOptionsMonitor<SlimsyOptions> slimsyOptions, IUmbracoContextAccessor umbracoContextAccessor, RteBlockRenderingValueConverter rteBlockRenderingValueConverter)
        {
            this._slimsyOptions = slimsyOptions.CurrentValue;
            this._umbracoContextAccessor = umbracoContextAccessor;
            this._rteBlockRenderingValueConverter = rteBlockRenderingValueConverter;
        }

        /// <summary>
        /// Generate SrcSet attribute value based on a width and height for the image cropped around the focal point using a specific image cropper property alias, output format and optional quality
        /// </summary>
        /// <param name="publishedContent"></param>
        /// <param name="width"></param>
        /// <param name="height"></param>
        /// <param name="propertyAlias"></param>
        /// <param name="quality"></param>
        /// <param name="outputFormat"></param>
        /// <param name="furtherOptions"></param>
        /// <returns>Url of image</returns>
        public IHtmlContent GetSrcSetUrls(IPublishedContent publishedContent, int width, int height, string propertyAlias = Constants.Conventions.Media.File, int? quality = null, string? outputFormat = "", string? furtherOptions = "")
        {
            return this.GetSrcSetUrls(new MediaWithCrops(publishedContent, null!, null!), width, height, propertyAlias, quality, outputFormat, furtherOptions);
        }

        /// <summary>
        /// Generate SrcSet attribute value based on a width and height for the image cropped around the focal point using a specific image cropper property alias, output format and optional quality
        /// </summary>
        /// <param name="mediaWithCrops"></param>
        /// <param name="width"></param>
        /// <param name="height"></param>
        /// <param name="propertyAlias"></param>
        /// <param name="quality"></param>
        /// <param name="outputFormat"></param>
        /// <param name="furtherOptions"></param>
        /// <returns>Url of image</returns>
        public IHtmlContent GetSrcSetUrls(MediaWithCrops mediaWithCrops, int width, int height, string propertyAlias = Constants.Conventions.Media.File, int? quality = null, string? outputFormat = "", string? furtherOptions = "")
        {
            return this.GetSrcSetUrlsCore(mediaWithCrops, width, height, null, propertyAlias, quality, outputFormat, furtherOptions);
        }

        /// <summary>
        /// Generate SrcSet attribute value based on a width and height for the image cropped around the focal point, or around an explicit anchor
        /// </summary>
        /// <param name="mediaWithCrops"></param>
        /// <param name="width"></param>
        /// <param name="height"></param>
        /// <param name="imageCropAnchor">Crop anchor, emitted as rmode=crop&amp;ranchor and wins over the media focal point</param>
        /// <param name="propertyAlias"></param>
        /// <param name="quality"></param>
        /// <param name="outputFormat"></param>
        /// <param name="furtherOptions"></param>
        /// <returns>Url of image</returns>
        public IHtmlContent GetSrcSetUrls(MediaWithCrops mediaWithCrops, int width, int height, ImageCropAnchor imageCropAnchor, string propertyAlias = Constants.Conventions.Media.File, int? quality = null, string? outputFormat = "", string? furtherOptions = "")
        {
            return this.GetSrcSetUrlsCore(mediaWithCrops, width, height, imageCropAnchor, propertyAlias, quality, outputFormat, furtherOptions);
        }

        private IHtmlContent GetSrcSetUrlsCore(MediaWithCrops mediaWithCrops, int width, int height, ImageCropAnchor? imageCropAnchor, string propertyAlias, int? quality, string? outputFormat, string? furtherOptions)
        {
            var w = this.WidthStep();
            var q = quality == null ? this.DefaultQuality() : quality;

            var outputStringBuilder = new StringBuilder();
            var heightRatio = (decimal)height / width;

            while (w <= this.MaxWidth(mediaWithCrops, ImageCropMode.Crop))
            {
                // insert crop as url src
                // Only insert it, if it is not going to be part of the existing srcset
                if (!IsMultiple(width, w) && UseCropAsSrc() && width < w && width > w - WidthStep())
                {
                    var cropStringSpecific = this.GetCropUrl(mediaWithCrops, width, height, propertyAlias, quality: q, imageCropAnchor: imageCropAnchor, preferFocalPoint: true,
                        furtherOptions: this.AdditionalParams(outputFormat, furtherOptions), htmlEncode: false).ToString();

                    outputStringBuilder.Append($"{cropStringSpecific} {width}w,");
                }

                var h = (int)Math.Round(w * heightRatio);
                var cropString = this.GetCropUrl(mediaWithCrops, w, h, propertyAlias, quality: q, imageCropAnchor: imageCropAnchor, preferFocalPoint: true,
                    furtherOptions: this.AdditionalParams(outputFormat, furtherOptions), htmlEncode: false).ToString();

                outputStringBuilder.Append($"{cropString} {w}w,");
                w += this.WidthStep();
            }

            // remove the last comma
            var outputString = outputStringBuilder.ToString().Substring(0, outputStringBuilder.Length - 1);

            return new HtmlString(HttpUtility.HtmlEncode(outputString));
        }

        /// <summary>
        /// Generate SrcSet attribute value based on a width and height for the image cropped using a specific mode and using a specific image cropper property alias, output format and optional quality
        /// </summary>
        /// <param name="publishedContent"></param>
        /// <param name="width"></param>
        /// <param name="height"></param>
        /// <param name="propertyAlias"></param>
        /// <param name="imageCropMode"></param>
        /// <param name="imageCropAnchor"></param>
        /// <param name="quality"></param>
        /// <param name="outputFormat"></param>
        /// <param name="furtherOptions"></param>
        /// <returns>Url of image</returns>
        public IHtmlContent GetSrcSetUrls(IPublishedContent publishedContent, int width, int height, ImageCropMode imageCropMode, ImageCropAnchor imageCropAnchor = ImageCropAnchor.Center, string propertyAlias = Constants.Conventions.Media.File, int? quality = null, string outputFormat = "", string furtherOptions = "")
        {
            var w = this.WidthStep();
            var q = quality == null ? this.DefaultQuality() : quality;

            var outputStringBuilder = new StringBuilder();
            var heightRatio = (decimal)height / width;

            while (w <= this.MaxWidth(publishedContent, imageCropMode))
            {
                // insert crop as url src
                if (!IsMultiple(width, w) && UseCropAsSrc() && width < w && width > w - WidthStep())
                {
                    var cropStringSpecific = this.GetCropUrl(publishedContent, width, height, propertyAlias, quality: q, imageCropMode: imageCropMode, imageCropAnchor: imageCropAnchor, preferFocalPoint: true,
                        furtherOptions: this.AdditionalParams(outputFormat, furtherOptions), htmlEncode: false).ToString();

                    outputStringBuilder.Append($"{cropStringSpecific} {width}w,");
                }

                var h = (int)Math.Round(w * heightRatio);
                var cropString = this.GetCropUrl(publishedContent, w, h, propertyAlias, quality: q, furtherOptions: this.AdditionalParams(outputFormat, furtherOptions), imageCropMode: imageCropMode, imageCropAnchor: imageCropAnchor, htmlEncode: false).ToString();

                outputStringBuilder.Append($"{cropString} {w}w,");
                w += this.WidthStep();
            }

            // remove the last comma
            var outputString = outputStringBuilder.ToString().Substring(0, outputStringBuilder.Length - 1);

            return new HtmlString(HttpUtility.HtmlEncode(outputString));

        }

        /// <summary>
        /// Generate SrcSet attribute value  based on a width and height for the image passing in a ratio for the image
        /// </summary>
        /// <param name="publishedContent"></param>
        /// <param name="aspectRatio"></param>
        /// <param name="propertyAlias"></param>
        /// <param name="quality"></param>
        /// <param name="outputFormat"></param>
        /// <param name="furtherOptions"></param>
        /// <returns>Url of image</returns>
        public IHtmlContent GetSrcSetUrls(IPublishedContent publishedContent, AspectRatio aspectRatio, string propertyAlias = Constants.Conventions.Media.File, int? quality = null, string outputFormat = "", string furtherOptions = "")
        {
            var w = this.WidthStep();
            var q = quality == null ? this.DefaultQuality() : quality;

            var outputStringBuilder = new StringBuilder();

            while (w <= this.MaxWidth(publishedContent, ImageCropMode.Crop))
            {
                var heightRatio = (decimal)aspectRatio.Height / aspectRatio.Width;

                var h = (int)Math.Round(w * heightRatio);

                outputStringBuilder.Append(
                    $"{this.GetCropUrl(publishedContent, w, h, propertyAlias, quality: q, preferFocalPoint: true, furtherOptions: AdditionalParams(outputFormat, furtherOptions), htmlEncode: false)} {w}w,");

                w += this.WidthStep();
            }

            // remove the last comma
            var outputString = outputStringBuilder.ToString().Substring(0, outputStringBuilder.Length - 1);

            return new HtmlString(HttpUtility.HtmlEncode(outputString));
        }

        /// <summary>
        /// Generate SrcSet attribute value based on a width and height for a static image
        /// </summary>
        /// <param name="url">The url of a image</param>
        /// <param name="width"></param>
        /// <param name="height"></param>
        /// <param name="maxWidth">The maximum width to generate urls for, this should be the actual width of the source image</param>
        /// <param name="quality"></param>
        /// <param name="imageCropMode"></param>
        /// <param name="imageCropAnchor"></param>
        /// <param name="outputFormat"></param>
        /// <returns>Url of image</returns>
        public IHtmlContent GetSrcSetUrls(string url, int width, int height, int maxWidth, int? quality = null, ImageCropMode? imageCropMode = null, ImageCropAnchor? imageCropAnchor = null, string outputFormat = "")
        {
            var w = this.WidthStep();
            var q = quality == null ? this.DefaultQuality() : quality;

            var outputStringBuilder = new StringBuilder();
            var heightRatio = (decimal)height / width;

            while (w <= maxWidth)
            {
                var h = (int)Math.Round(w * heightRatio);
                outputStringBuilder.Append(
                    $"{this.GetCropUrl(url, w, h, imageCropMode: imageCropMode, imageCropAnchor: imageCropAnchor, quality: q, preferFocalPoint: true, furtherOptions: AdditionalParams(outputFormat), htmlEncode: false)} {w}w,");
                w += this.WidthStep();
            }

            // remove the last comma
            var outputString = outputStringBuilder.ToString().Substring(0, outputStringBuilder.Length - 1);

            return new HtmlString(HttpUtility.HtmlEncode(outputString));
        }

        #region Pre defined crops

        /// <summary>
        /// Generate SrcSet attribute value based on a predefined crop using a specific image cropper property alias, output format and optional quality
        /// </summary>
        /// <param name="publishedContent"></param>
        /// <param name="cropAlias"></param>
        /// <param name="propertyAlias"></param>
        /// <param name="quality"></param>
        /// <param name="outputFormat"></param>
        /// <param name="furtherOptions"></param>
        /// <returns>Url of image</returns>
        public IHtmlContent GetSrcSetUrls(IPublishedContent publishedContent, string cropAlias, string propertyAlias = Constants.Conventions.Media.File, int? quality = null, string outputFormat = "", string furtherOptions = "")
        {
            var w = this.WidthStep();
            var q = quality == null ? this.DefaultQuality() : quality;

            var outputStringBuilder = new StringBuilder();
            var outputString = string.Empty;

            var imageCrops = publishedContent.Value<ImageCropperValue>(propertyAlias);
            var crop = imageCrops?.Crops?.FirstOrDefault(x => x.Alias.InvariantEquals(cropAlias));

            var additionalParams = this.AdditionalParams(outputFormat, furtherOptions);

            if (crop != null)
            {
                var heightRatio = (decimal)crop.Height / crop.Width;
                while (w <= this.MaxWidth(publishedContent, ImageCropMode.Crop))
                {
                    var h = (int)Math.Round(w * heightRatio);
                    outputStringBuilder.Append(
                        $"{this.GetCropUrl(publishedContent, w, h, propertyAlias, cropAlias, q, furtherOptions: additionalParams, htmlEncode: false)} {w}w,");
                    w += this.WidthStep();
                }

                // remove the last comma
                outputString = outputStringBuilder.ToString().Substring(0, outputStringBuilder.Length - 1);
            }
            else if (imageCrops != null)
            {
                // this code would execute if a predefined crop has been added to the data type but this media item hasn't been re-saved
                var cropperConfiguration = (ImageCropperConfiguration?)publishedContent.Properties.FirstOrDefault(x => x.Alias != null && x.Alias == propertyAlias)?.PropertyType.DataType.ConfigurationObject;

                ImageCropperConfiguration.Crop? cropConfiguration = null;
                if (cropperConfiguration?.Crops != null)
                {
                    cropConfiguration = cropperConfiguration.Crops.FirstOrDefault(c => c.Alias == cropAlias);
                }

                if (cropConfiguration != null)
                {
                    // auto generate using focal point
                    return this.GetSrcSetUrls(publishedContent, cropConfiguration.Width,
                        cropConfiguration.Height, propertyAlias, outputFormat: outputFormat, quality: q, furtherOptions: additionalParams);
                }
                else
                {
                    //  crop doesn't exist, return a square
                    return this.GetSrcSetUrls(publishedContent, 100, 100, propertyAlias, outputFormat: outputFormat, quality: q, furtherOptions: additionalParams);
                }
            }

            return new HtmlString(HttpUtility.HtmlEncode(outputString));
        }

        /// <summary>
        /// Generate SrcSet attribute value based on a predefined crop using a specific image cropper property alias, output format and optional quality
        /// </summary>
        /// <param name="mediaWithCrops"></param>
        /// <param name="cropAlias"></param>
        /// <param name="propertyAlias"></param>
        /// <param name="quality"></param>
        /// <param name="outputFormat"></param>
        /// <param name="furtherOptions"></param>
        /// <param name="startingWidth"></param>
        /// <param name="maxWidth"></param>
        /// <returns>Url of image</returns>
        public IHtmlContent GetSrcSetUrls(MediaWithCrops mediaWithCrops, string cropAlias, string propertyAlias = Constants.Conventions.Media.File, int? quality = null, string? outputFormat = "", string? furtherOptions = "", int startingWidth = 0, int maxWidth = 0)
        {
            var w = startingWidth > 0 ? startingWidth : this.WidthStep();
            maxWidth = maxWidth > 0 ? maxWidth : this.MaxWidth(mediaWithCrops.Content, ImageCropMode.Crop);
            var q = quality == null ? this.DefaultQuality() : quality;

            var outputStringBuilder = new StringBuilder();
            var outputString = string.Empty;

            var globalImageCrops = mediaWithCrops.Value<ImageCropperValue>(propertyAlias);

            var mergedImageCrops = globalImageCrops != null ? globalImageCrops.Merge(mediaWithCrops.LocalCrops) : mediaWithCrops.LocalCrops;

            var crop = mergedImageCrops?.Crops?.FirstOrDefault(x => x.Alias.InvariantEquals(cropAlias));

            var additionalParams = this.AdditionalParams(outputFormat, furtherOptions);

            if (crop != null)
            {
                // When the image is smaller than the mobile breakpoint, startingWidth can exceed maxWidth.
                // Clamp w to maxWidth so at least one srcset entry is generated for the crop.
                if (w > maxWidth)
                {
                    w = maxWidth;
                }

                var heightRatio = (decimal)crop.Height / crop.Width;
                while (w <= maxWidth)
                {
                    var h = (int)Math.Round(w * heightRatio);
                    outputStringBuilder.Append(
                        $"{this.GetCropUrl(mediaWithCrops, w, h, propertyAlias, cropAlias, q, furtherOptions: additionalParams, htmlEncode: false)} {w}w,");
                    w += this.WidthStep();
                }

                if (outputStringBuilder.Length > 0)
                {
                    // remove the last comma
                    outputString = outputStringBuilder.ToString().Substring(0, outputStringBuilder.Length - 1);
                }
            }

            return new HtmlString(HttpUtility.HtmlEncode(outputString));
        }

        #endregion

        #region Internal Functions

        internal static string? MimeType(string fileExtension)
        {
            string? mimeType = null;
            switch (fileExtension)
            {
                case "jpg":
                    mimeType = "image/jpeg";
                    break;
                case "jpeg":
                    mimeType = "image/jpeg";
                    break;
                case "png":
                    mimeType = "image/png";
                    break;
                case "gif":
                    mimeType = "image/gif";
                    break;
                case "webp":
                    mimeType = "image/webp";
                    break;
                case "avif":
                    mimeType = "image/avif";
                    break;
                case "jxl":
                    mimeType = "image/jxl";
                    break;
            }

            return mimeType;
        }

        private IPublishedContent? GetAnyTypePublishedContent(GuidUdi guidUdi)
        {
            if (_umbracoContextAccessor.TryGetUmbracoContext(out var context))
            {
                switch (guidUdi.EntityType)
                {
                    case Constants.UdiEntityType.Media:
                        return context.Media?.GetById(guidUdi.Guid);

                    case Constants.UdiEntityType.Document:
                        return context.Content?.GetById(guidUdi.Guid);

                    default:
                        return null;
                }
            }
            else
            {
                return null;
            }

        }

        private int DefaultQuality()
        {
            return this._slimsyOptions.DefaultQuality;
        }

        private int WidthStep()
        {
            return this._slimsyOptions.WidthStep;
        }

        private bool UseCropAsSrc()
        {
            return this._slimsyOptions.UseCropAsSrc;
        }

        private static bool IsMultiple(int x, int n)
        {
            return (x % n) == 0;
        }

        private int MaxWidth(IPublishedContent publishedContent, ImageCropMode imageCropMode)
        {
            var maxWidth = this._slimsyOptions.MaxWidth;

            // if publishedContent is a media item we can see if we can get the source image width & height
            if (publishedContent.ContentType.ItemType == PublishedItemType.Media && imageCropMode != ImageCropMode.BoxPad)
            {
                var sourceWidth = publishedContent.Value<int>(Constants.Conventions.Media.Width);

                // if source width is less than max width then we should stop at source width
                if (sourceWidth < maxWidth)
                {
                    maxWidth = sourceWidth;
                }

                // if the source image is less than the step then max width should be the first step
                if (maxWidth < this.WidthStep())
                {
                    maxWidth = this.WidthStep();
                }
            }

            return maxWidth;
        }

        private string ProcessFurtherOptions(bool addSourceDimensions, bool autoOrient, ImageCropMode? imageCropMode, string? furtherOptions = null,
            IPublishedContent? mediaItem = null, ImageCropAnchor? imageCropAnchor = null, string? cropAlias = null,
            string propertyAlias = Constants.Conventions.Media.File, ImageCropperValue? cropperValue = null)
        {
            var returnString = new StringBuilder();

            if (!string.IsNullOrEmpty(furtherOptions))
            {
                returnString.Append(furtherOptions);
            }

            returnString.Append(CropAnchorOptions(imageCropMode, imageCropAnchor, cropAlias, furtherOptions, mediaItem, propertyAlias, cropperValue));

            if (autoOrient)
            {
                returnString.Append($"&autoorient=true");
            }

            if (imageCropMode == ImageCropMode.BoxPad && furtherOptions != null && !furtherOptions.Contains("bgcolor"))
            {
                var slimsyBgColor = this._slimsyOptions.BackgroundColor;
                var bgColor = slimsyBgColor != "false" ? slimsyBgColor : string.Empty;

                if (!string.IsNullOrEmpty(bgColor))
                {
                    returnString.Append($"&bgcolor={bgColor}");
                }
            }

            if (addSourceDimensions && mediaItem != null)
            {
                var sourceHeight = mediaItem.Value<int?>(Constants.Conventions.Media.Height);
                var sourceWidth = mediaItem.Value<int?>(Constants.Conventions.Media.Width);

                if (sourceWidth != null)
                {
                    returnString.Append($"&sourceWidth={sourceWidth}");
                }
                if (sourceHeight != null)
                {
                    returnString.Append($"&sourceHeight={sourceHeight}");
                }
            }

            return returnString.ToString();
        }
        /// <summary>
        /// Umbraco core's GetCropUrl silently drops the anchor when the image has an image cropper value and the mode is Crop (or null),
        /// so ImageSharp would always crop from the centre. Emit the equivalent ImageSharp options ourselves.
        /// An explicit anchor wins over the media focal point (the rxy core adds is stripped from the final url, see StripFocalPointWhenAnchored).
        /// Only emitted when the media has an image cropper value, as that is the only case core drops the anchor.
        /// Not emitted for Center/no anchor, crop aliases (the crop coordinates decide),
        /// for any mode other than Crop (core handles those) or when the caller already supplied rmode/ranchor.
        /// </summary>
        private static string CropAnchorOptions(ImageCropMode? imageCropMode, ImageCropAnchor? imageCropAnchor, string? cropAlias, string? furtherOptions,
            IPublishedContent? mediaItem, string propertyAlias, ImageCropperValue? cropperValue)
        {
            if (imageCropAnchor == null || imageCropAnchor == ImageCropAnchor.Center
                || (imageCropMode != null && imageCropMode != ImageCropMode.Crop)
                || !string.IsNullOrWhiteSpace(cropAlias))
            {
                return string.Empty;
            }

            // an explicit non-Crop mode from the caller wins, there is nothing for us to add
            var callerMode = QueryValue(furtherOptions, "rmode");
            if (callerMode != null && !string.Equals(callerMode, "crop", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            // without a cropper value core takes its other branch and writes mode and anchor itself, adding ours would duplicate the keys
            cropperValue ??= mediaItem?.Value<ImageCropperValue>(propertyAlias);
            if (cropperValue == null)
            {
                return string.Empty;
            }

            // merge each key independently so a caller supplied rmode or ranchor is kept and the other one is still added
            var options = new StringBuilder();
            if (callerMode == null)
            {
                options.Append("&rmode=crop");
            }

            if (!HasQueryKey(furtherOptions, "ranchor"))
            {
                options.Append($"&ranchor={imageCropAnchor.Value.ToString().ToLowerInvariant()}");
            }

            return options.ToString();
        }

        /// <summary>
        /// True when the call crops by anchor/focal point rather than by crop alias or another mode, so an anchor in the url
        /// (ours or the caller's) is what positions the crop
        /// </summary>
        private static bool IsCropContext(ImageCropMode? imageCropMode, string? cropAlias) =>
            (imageCropMode == null || imageCropMode == ImageCropMode.Crop) && string.IsNullOrWhiteSpace(cropAlias);

        private static string? QueryValue(string? options, string key)
        {
            var pair = options?.TrimStart('?', '&').Split('&').FirstOrDefault(p => string.Equals(p.Split('=')[0], key, StringComparison.OrdinalIgnoreCase));
            return pair == null ? null : (pair.Contains('=') ? pair[(pair.IndexOf('=') + 1)..] : string.Empty);
        }

        private static bool HasQueryKey(string? options, string key) =>
            options != null && options.TrimStart('?', '&').Split('&').Any(p => string.Equals(p.Split('=')[0], key, StringComparison.OrdinalIgnoreCase));

        private static ImageCropperValue? ParseCropperValue(string? json)
        {
            if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("{"))
            {
                return null;
            }

            try
            {
                return System.Text.Json.JsonSerializer.Deserialize<ImageCropperValue>(json, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (System.Text.Json.JsonException)
            {
                return null;
            }
        }

        private string AdditionalParams(string? outputFormat = null, string? furtherOptions = null)
        {
            if (string.IsNullOrEmpty(outputFormat) && _slimsyOptions.Format != null)
            {
                outputFormat = this._slimsyOptions.Format;
            }

            //var slimsyBgColor = this._slimsyOptions.BackgroundColor;
            //var bgColor = slimsyBgColor != null && slimsyBgColor != "false" ? slimsyBgColor : string.Empty;

            var returnString = new StringBuilder();

            //if (!string.IsNullOrEmpty(bgColor))
            //{
            //    returnString.Append($"&bgcolor={bgColor}");
            //}

            if (!string.IsNullOrEmpty(furtherOptions))
            {
                returnString.Append(furtherOptions);
            }

            if (!string.IsNullOrEmpty(outputFormat))
            {
                returnString.Append($"&format={outputFormat}");
            }

            return returnString.ToString();
        }

        private string ConvertImgToResponsiveInternal(string html, bool generateLqip = true,
            bool removeStyleAttribute = false, bool removeUdiAttribute = true, bool roundWidthHeight = true,
            bool renderPicture = false, string[]? pictureSources = null)
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            // https://stackoverflow.com/questions/759355/image-tag-not-closing-with-htmlagilitypack
            if (HtmlNode.ElementsFlags.ContainsKey("img"))
            {
                HtmlNode.ElementsFlags["img"] = HtmlElementFlag.Closed;
            }
            else
            {
                HtmlNode.ElementsFlags.Add("img", HtmlElementFlag.Closed);
            }
            if (HtmlNode.ElementsFlags.ContainsKey("source"))
            {
                HtmlNode.ElementsFlags["source"] = HtmlElementFlag.Closed;
            }
            else
            {
                HtmlNode.ElementsFlags.Add("source", HtmlElementFlag.Closed);
            }

            if (!doc.ParseErrors.Any() && doc.DocumentNode != null)
            {
                // Find all images
                var imgNodes = doc.DocumentNode.SelectNodes("//img");

                if (imgNodes != null)
                {
                    var modified = false;

                    foreach (var imgElement in imgNodes)
                    {
                        var img = imgElement;

                        if (renderPicture)
                        {
                            var newImg = img.CloneNode(true);

                            // change img to picture and add new img as child
                            imgElement.Name = "picture";
                            imgElement.RemoveAll();
                            imgElement.ChildNodes.Add(newImg);
                            img = imgElement.FirstChild!;
                        }

                        var srcAttr = img.Attributes.FirstOrDefault(x => x.Name == "src");
                        var udiAttr = img.Attributes.FirstOrDefault(x => x.Name == "data-udi");
                        var classAttr = img.Attributes.FirstOrDefault(x => x.Name == "class");

                        var widthAttr = img.Attributes.FirstOrDefault(x => x.Name == "width");
                        var heightAttr = img.Attributes.FirstOrDefault(x => x.Name == "height");

                        if (srcAttr != null)
                        {
                            // html decode the url as variables encoded in tinymce
                            var src = HttpUtility.HtmlDecode(srcAttr.Value) ?? string.Empty;

                            var hasQueryString = src.InvariantContains("?");
                            NameValueCollection queryStringCollection;

                            int? width = null, height = null;
                            if (widthAttr != null && heightAttr != null && decimal.TryParse(widthAttr.Value, out var outWidth) && decimal.TryParse(heightAttr.Value, out var outHeight))
                            {
                                width = (int)Math.Round(outWidth);
                                height = (int)Math.Round(outHeight);

                            }
                            else if (hasQueryString)
                            {
                                queryStringCollection = HttpUtility.ParseQueryString(src.Substring(src.IndexOf('?')));
                                // ensure case of variables doesn't cause trouble
                                IDictionary<string, string?> queryString = queryStringCollection.AllKeys.ToDictionary(k => k?.ToLowerInvariant() ?? "", k => queryStringCollection[k]);

                                if (queryString.TryGetValue("width", out var widthValue))
                                {
                                    if (decimal.TryParse(widthValue, out var decWidth))
                                    {
                                        width = (int)Math.Round(decWidth);
                                    }
                                }
                                if (queryString.TryGetValue("height", out var heightValue))
                                {
                                    if (decimal.TryParse(heightValue, out var decHeight))
                                    {
                                        height = (int)Math.Round(decHeight);
                                    }
                                }
                            }
                            else
                            {
                                // no querystring at all & no attributes, set width to first step
                                width = WidthStep();
                            }

                            if (udiAttr != null)
                            {
                                // Umbraco media
                                GuidUdi? guidUdi;
                                if (UdiParser.TryParse(udiAttr.Value, out guidUdi))
                                {
                                    var node = this.GetAnyTypePublishedContent(guidUdi);
                                    if (node == null) continue;

                                    // Only height in the RTE, convert to width
                                    if ((width is null or 0) && (height is > 0))
                                    {
                                        var sourceWidth = node.Value<int?>(Constants.Conventions.Media.Width);
                                        var sourceHeight = node.Value<int?>(Constants.Conventions.Media.Height);

                                        if (sourceWidth != null && sourceHeight != null)
                                        {
                                            var widthRatio = (decimal)sourceWidth / sourceHeight;
                                            width = (int)Math.Round((decimal)(height * widthRatio)!);
                                        }
                                    }

                                    // we have hopefully done everything we can to ensure we have a width
                                    if (width > 0)
                                    {
                                        // if height is null set to 0
                                        height ??= 0;
                                        // change the src attribute to data-src
                                        srcAttr.Name = "data-src";
                                        if (roundWidthHeight)
                                        {
                                            var roundedUrl = this.GetCropUrl(node, width, height,
                                                imageCropMode: ImageCropMode.Pad, preferFocalPoint: true);
                                            srcAttr.Value = roundedUrl?.ToString() ?? "";
                                        }

                                        var srcSet = this.GetSrcSetUrls(node, (int)width, (int)height);

                                        IHtmlContent? defaultLqip = null;
                                        if (generateLqip)
                                        {
                                            defaultLqip = this.GetCropUrl(node, width, height, quality: 30,
                                                furtherOptions: "&format=auto", preferFocalPoint: true);
                                        }

                                        if (renderPicture)
                                        {
                                            var umbracoExtension = node.Value<string>(Constants.Conventions.Media.Extension);

                                            if (pictureSources == null || !pictureSources.Contains(umbracoExtension))
                                            {
                                                var mimeType = MimeType(umbracoExtension ?? "jpg") ?? "image/jpeg";
                                                var defaultSource = HtmlNode.CreateNode($"<source data-srcset=\"{srcSet.ToString()}\" type=\"{mimeType}\" data-sizes=\"auto\" />");
                                                if (generateLqip && defaultLqip != null)
                                                {
                                                    defaultSource.Attributes.Add("srcset", defaultLqip.ToString() ?? "");
                                                }

                                                imgElement.ChildNodes.Insert(0, defaultSource);
                                            }

                                            if (pictureSources != null)
                                            {
                                                foreach (var source in pictureSources.Reverse())
                                                {
                                                    var srcSetForSource = this.GetSrcSetUrls(node, (int)width,
                                                        (int)height, outputFormat: source);
                                                    var sourceMimeType = MimeType(source) ?? "image/jpeg";
                                                    var sourceElement =
                                                        HtmlNode.CreateNode(
                                                            $"<source data-srcset=\"{srcSetForSource.ToString()}\" type=\"{sourceMimeType}\" data-sizes=\"auto\" />");

                                                    if (generateLqip)
                                                    {
                                                        var sourceLqip = this.GetCropUrl(node, width, height, quality: 30,
                                                            furtherOptions: $"&format={source}", preferFocalPoint: true);
                                                        sourceElement.Attributes.Add("srcset", sourceLqip?.ToString() ?? "");
                                                    }

                                                    imgElement.ChildNodes.Insert(0, sourceElement);
                                                }
                                            }
                                        }
                                        else
                                        {
                                            img.Attributes.Add("data-srcset", srcSet.ToString() ?? "");
                                        }

                                        img.Attributes.Add("data-sizes", "auto");

                                        if (generateLqip && defaultLqip != null)
                                        {
                                            img.Attributes.Add("src", defaultLqip.ToString() ?? "");
                                        }

                                        if (classAttr != null)
                                        {
                                            classAttr.Value = $"{classAttr.Value} lazyload";
                                        }
                                        else
                                        {
                                            img.Attributes.Add("class", "lazyload");
                                        }

                                        if (removeStyleAttribute)
                                        {
                                            img.Attributes.Remove("style");
                                        }

                                        if (removeUdiAttribute)
                                        {
                                            img.Attributes.Remove("data-udi");
                                        }

                                        // set img attributes
                                        if (width > 0 && height > 0 && widthAttr != null && heightAttr != null)
                                        {
                                            widthAttr.Value = width?.ToString() ?? "";
                                            heightAttr.Value = height?.ToString() ?? "";
                                        }

                                        modified = true;
                                    }
                                }
                            }
                        }
                    }

                    if (modified)
                    {
                        return doc.DocumentNode.OuterHtml;
                    }
                }
            }

            return html;
        }

        #endregion

        #region GetCropUrl proxies

        /// <summary>
        /// Gets the ImageSharp Url of a media item by the crop alias (using default media item property alias of "umbracoFile").
        /// </summary>
        /// <param name="mediaItem">
        /// The IPublishedContent item.
        /// </param>
        /// <param name="cropAlias">
        /// The crop alias e.g. thumbnail
        /// </param>
        /// <param name="htmlEncode">
        /// Whether to HTML encode this URL - default is true - w3c standards require HTML attributes to be HTML encoded but this can be
        /// set to false if using the result of this method for CSS.
        /// </param>
        /// <returns></returns>
        public IHtmlContent GetCropUrl(IPublishedContent mediaItem, string cropAlias,
        bool htmlEncode = true)
        {
            if (mediaItem == null) return EmptyHtmlString;

            var url = mediaItem.GetCropUrl(cropAlias: cropAlias, useCropDimensions: true, furtherOptions: ProcessFurtherOptions(_slimsyOptions.AppendSourceDimensions, _slimsyOptions.AutoOrient, ImageCropMode.Crop, mediaItem: mediaItem)).AdditionalProcess(_slimsyOptions.ForceRefresh, _slimsyOptions.EncodeCommas);
            return htmlEncode ? new HtmlString(HttpUtility.HtmlEncode(url)) : new HtmlString(url);
        }

        /// <summary>
        /// Gets the ImageSharp Url by the crop alias using the specified property containing the image cropper Json data on the IPublishedContent item.
        /// </summary>
        /// <param name="mediaItem">
        /// The IPublishedContent item.
        /// </param>
        /// <param name="propertyAlias">
        /// The property alias of the property containing the Json data e.g. umbracoFile
        /// </param>
        /// <param name="cropAlias">
        /// The crop alias e.g. thumbnail
        /// </param>
        /// <param name="htmlEncode">
        /// Whether to HTML encode this URL - default is true - w3c standards require HTML attributes to be HTML encoded but this can be
        /// set to false if using the result of this method for CSS.
        /// </param>
        /// <returns>
        /// The ImageSharp.Web Url.
        /// </returns>
        public IHtmlContent GetCropUrl(IPublishedContent mediaItem, string propertyAlias,
            string cropAlias, bool htmlEncode = true)
        {
            if (mediaItem == null) return EmptyHtmlString;

            var url = mediaItem.GetCropUrl(propertyAlias: propertyAlias, cropAlias: cropAlias, useCropDimensions: true, furtherOptions: ProcessFurtherOptions(_slimsyOptions.AppendSourceDimensions, _slimsyOptions.AutoOrient, ImageCropMode.Crop, mediaItem: mediaItem)).AdditionalProcess(_slimsyOptions.ForceRefresh, _slimsyOptions.EncodeCommas);
            return htmlEncode ? new HtmlString(HttpUtility.HtmlEncode(url)) : new HtmlString(url);
        }

        /// <summary>
        /// Gets the ImageSharp Url from the image path.
        /// </summary>
        /// <param name="mediaItem">
        /// The IPublishedContent item.
        /// </param>
        /// <param name="width">
        /// The width of the output image.
        /// </param>
        /// <param name="height">
        /// The height of the output image.
        /// </param>
        /// <param name="propertyAlias">
        /// Property alias of the property containing the Json data.
        /// </param>
        /// <param name="cropAlias">
        /// The crop alias.
        /// </param>
        /// <param name="quality">
        /// Quality percentage of the output image.
        /// </param>
        /// <param name="imageCropMode">
        /// The image crop mode.
        /// </param>
        /// <param name="imageCropAnchor">
        /// The image crop anchor.
        /// </param>
        /// <param name="preferFocalPoint">
        /// Use focal point to generate an output image using the focal point instead of the predefined crop if there is one
        /// </param>
        /// <param name="useCropDimensions">
        /// Use crop dimensions to have the output image sized according to the predefined crop sizes, this will override the width and height parameters
        /// </param>
        /// <param name="cacheBuster">
        /// Add a serialized date of the last edit of the item to ensure client cache refresh when updated
        /// </param>
        /// <param name="furtherOptions">
        /// These are any query string parameters (formatted as query strings) that ImageSharp supports. For example:
        /// <example>
        /// <![CDATA[
        /// furtherOptions: "&bgcolor=fff"
        /// ]]>
        /// </example>
        /// </param>
        /// <param name="ratioMode">
        /// Use a dimension as a ratio
        /// </param>
        /// <param name="upScale">
        /// If the image should be upscaled to requested dimensions
        /// </param>
        /// <param name="htmlEncode">
        /// Whether to HTML encode this URL - default is true - w3c standards require HTML attributes to be HTML encoded but this can be
        /// set to false if using the result of this method for CSS.
        /// </param>
        /// <returns>
        /// The <see cref="string"/>.
        /// </returns>
        public IHtmlContent GetCropUrl(IPublishedContent mediaItem,
            int? width = null,
            int? height = null,
            string propertyAlias = Constants.Conventions.Media.File,
            string? cropAlias = null,
            int? quality = null,
            ImageCropMode? imageCropMode = null,
            ImageCropAnchor? imageCropAnchor = null,
            bool preferFocalPoint = false,
            bool useCropDimensions = false,
            bool cacheBuster = true,
            string? furtherOptions = null,
            bool htmlEncode = true)
        {
            if (mediaItem == null) return EmptyHtmlString;

            // a dimension of 0 means "not set", omit it from the url rather than rendering e.g. height=0
            width = width > 0 ? width : null;
            height = height > 0 ? height : null;

            var url = mediaItem.GetCropUrl(width: width, height: height, propertyAlias: propertyAlias, cropAlias: cropAlias, quality: quality, imageCropMode: imageCropMode,
                imageCropAnchor: imageCropAnchor, preferFocalPoint: preferFocalPoint, useCropDimensions: useCropDimensions, cacheBuster: cacheBuster, furtherOptions: ProcessFurtherOptions(_slimsyOptions.AppendSourceDimensions, _slimsyOptions.AutoOrient, imageCropMode, furtherOptions, mediaItem, imageCropAnchor, cropAlias, propertyAlias)).StripFocalPointWhenAnchored(IsCropContext(imageCropMode, cropAlias)).AdditionalProcess(_slimsyOptions.ForceRefresh, _slimsyOptions.EncodeCommas);
            return htmlEncode ? new HtmlString(HttpUtility.HtmlEncode(url)) : new HtmlString(url);
        }

        /// <summary>
        /// Gets the ImageSharp Url from the image path.
        /// </summary>
        /// <param name="imageUrl">
        /// The image url.
        /// </param>
        /// <param name="width">
        /// The width of the output image.
        /// </param>
        /// <param name="height">
        /// The height of the output image.
        /// </param>
        /// <param name="imageCropperValue">
        /// The Json data from the Umbraco Core Image Cropper property editor
        /// </param>
        /// <param name="cropAlias">
        /// The crop alias.
        /// </param>
        /// <param name="quality">
        /// Quality percentage of the output image.
        /// </param>
        /// <param name="imageCropMode">
        /// The image crop mode.
        /// </param>
        /// <param name="imageCropAnchor">
        /// The image crop anchor.
        /// </param>
        /// <param name="preferFocalPoint">
        /// Use focal point to generate an output image using the focal point instead of the predefined crop if there is one
        /// </param>
        /// <param name="useCropDimensions">
        /// Use crop dimensions to have the output image sized according to the predefined crop sizes, this will override the width and height parameters
        /// </param>
        /// <param name="cacheBusterValue">
        /// Add a serialized date of the last edit of the item to ensure client cache refresh when updated
        /// </param>
        /// <param name="furtherOptions">
        /// These are any query string parameters (formatted as query strings) that ImageSharp supports. For example:
        /// <example>
        /// <![CDATA[
        /// furtherOptions: "&bgcolor=fff"
        /// ]]>
        /// </example>
        /// </param>
        /// <param name="ratioMode">
        /// Use a dimension as a ratio
        /// </param>
        /// <param name="upScale">
        /// If the image should be upscaled to requested dimensions
        /// </param>
        /// <param name="htmlEncode">
        /// Whether to HTML encode this URL - default is true - w3c standards require HTML attributes to be HTML encoded but this can be
        /// set to false if using the result of this method for CSS.
        /// </param>
        /// <returns>
        /// The <see cref="string"/>.
        /// </returns>
        public IHtmlContent GetCropUrl(
            string imageUrl,
            int? width = null,
            int? height = null,
            string? imageCropperValue = null,
            string? cropAlias = null,
            int? quality = null,
            ImageCropMode? imageCropMode = null,
            ImageCropAnchor? imageCropAnchor = null,
            bool preferFocalPoint = false,
            bool useCropDimensions = false,
            string? cacheBusterValue = null,
            string? furtherOptions = null,
            bool htmlEncode = true)
        {
            // a dimension of 0 means "not set", omit it from the url rather than rendering e.g. height=0
            width = width > 0 ? width : null;
            height = height > 0 ? height : null;

            var url = imageUrl.GetCropUrl(width, height, imageCropperValue, cropAlias, quality, imageCropMode, imageCropAnchor, preferFocalPoint, useCropDimensions, cacheBusterValue, ProcessFurtherOptions(_slimsyOptions.AppendSourceDimensions, _slimsyOptions.AutoOrient, imageCropMode, furtherOptions, null, imageCropAnchor, cropAlias, cropperValue: ParseCropperValue(imageCropperValue))).StripFocalPointWhenAnchored(IsCropContext(imageCropMode, cropAlias)).AdditionalProcess(_slimsyOptions.ForceRefresh, _slimsyOptions.EncodeCommas);
            return htmlEncode ? new HtmlString(HttpUtility.HtmlEncode(url)) : new HtmlString(url);
        }

        public IHtmlContent GetCropUrl(
            ImageCropperValue imageCropperValue,
            int? width = null,
            int? height = null,
            string? cropAlias = null,
            int? quality = null,
            ImageCropMode? imageCropMode = null,
            ImageCropAnchor? imageCropAnchor = null,
            bool preferFocalPoint = false,
            bool useCropDimensions = false,
            string? cacheBusterValue = null,
            string? furtherOptions = null,
            bool htmlEncode = true)
        {
            if (imageCropperValue == null) return EmptyHtmlString;

            // a dimension of 0 means "not set", omit it from the url rather than rendering e.g. height=0
            width = width > 0 ? width : null;
            height = height > 0 ? height : null;

            var imageUrl = imageCropperValue.Src;
            var url = imageUrl?.GetCropUrl(imageCropperValue, width, height, cropAlias, quality, imageCropMode,
                imageCropAnchor, preferFocalPoint, useCropDimensions, cacheBusterValue, ProcessFurtherOptions(_slimsyOptions.AppendSourceDimensions, _slimsyOptions.AutoOrient, imageCropMode, furtherOptions, null, imageCropAnchor, cropAlias, cropperValue: imageCropperValue)).StripFocalPointWhenAnchored(IsCropContext(imageCropMode, cropAlias)).AdditionalProcess(_slimsyOptions.ForceRefresh, _slimsyOptions.EncodeCommas);
            return htmlEncode ? new HtmlString(HttpUtility.HtmlEncode(url)) : new HtmlString(url);
        }

        public IHtmlContent GetCropUrl(
            MediaWithCrops mediaWithCrops,
            int? width = null,
            int? height = null,
            string propertyAlias = Constants.Conventions.Media.File,
            string? cropAlias = null,
            int? quality = null,
            ImageCropMode? imageCropMode = null,
            ImageCropAnchor? imageCropAnchor = null,
            bool preferFocalPoint = false,
            bool useCropDimensions = false,
            bool cacheBuster = true,
            string? furtherOptions = null,
            UrlMode urlMode = UrlMode.Default,
            bool htmlEncode = true)
        {
            // a dimension of 0 means "not set", omit it from the url rather than rendering e.g. height=0
            width = width > 0 ? width : null;
            height = height > 0 ? height : null;

            var url = mediaWithCrops.GetCropUrl(width, height, propertyAlias, cropAlias, quality, imageCropMode, imageCropAnchor, preferFocalPoint, useCropDimensions, cacheBuster, ProcessFurtherOptions(_slimsyOptions.AppendSourceDimensions, _slimsyOptions.AutoOrient, imageCropMode, furtherOptions, mediaWithCrops, imageCropAnchor, cropAlias, propertyAlias), urlMode).StripFocalPointWhenAnchored(IsCropContext(imageCropMode, cropAlias)).AdditionalProcess(_slimsyOptions.ForceRefresh, _slimsyOptions.EncodeCommas);
            return htmlEncode ? new HtmlString(HttpUtility.HtmlEncode(url)) : new HtmlString(url);
        }
        #endregion

        #region HTML Helpers

        /// <summary>
        /// Convert img to img srcset, extracts width and height from querystrings
        /// </summary>
        /// <param name="sourceValueHtml">This html value should be the source value from and Umbraco property or a raw grid RTE value</param>
        /// <param name="propertyType"></param>
        /// <param name="generateLqip"></param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by TinyMce to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <returns>HTML Markup</returns>
        private IHtmlEncodedString ConvertImgToResponsive(IPublishedElement publishedElement, string sourceValueHtml, IPublishedPropertyType? propertyType, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null)
        {

            // We have the raw value so we need to run it through the value converter to ensure that links and macros are rendered
            var intermediateValue = this._rteBlockRenderingValueConverter.ConvertSourceToIntermediate(publishedElement, propertyType!, sourceValueHtml, false);
            var richTextEditorIntermediateValue = intermediateValue as IRichTextEditorIntermediateValue;

            var source = this.ConvertImgToResponsiveInternal(richTextEditorIntermediateValue!.Markup, generateLqip, removeStyleAttribute, renderPicture: renderPicture, pictureSources: pictureSources);

            var slimsyRichTextEditorIntermediateValue = new RichTextEditorIntermediateValue()
            {
                Markup = source,
                RichTextBlockModel = richTextEditorIntermediateValue.RichTextBlockModel
            };

            var objectValue = this._rteBlockRenderingValueConverter.ConvertIntermediateToObject(null!, propertyType!, 0, slimsyRichTextEditorIntermediateValue, false);
            return (objectValue as IHtmlEncodedString) ?? new HtmlEncodedString("");
        }

        /// <summary>
        /// Convert img to img srcset, first letting a callback change the saved markup, extracts width and height from querystrings
        /// </summary>
        /// <param name="publishedElement"></param>
        /// <param name="sourceValueHtml">This html value should be the source value from an Umbraco property</param>
        /// <param name="propertyType"></param>
        /// <param name="generateLqip"></param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by the rich text editor to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <param name="processMarkup">Changes the saved markup before Slimsy converts its images; null for none</param>
        /// <returns>HTML Markup</returns>
        private async Task<IHtmlEncodedString> ConvertImgToResponsiveAsync(IPublishedElement publishedElement, string sourceValueHtml, IPublishedPropertyType? propertyType, bool generateLqip, bool removeStyleAttribute, bool renderPicture, string[]? pictureSources, Func<string, Task<string>>? processMarkup)
        {
            // We have the raw value so we need to run it through the value converter to ensure that links and macros are rendered
            var intermediateValue = this._rteBlockRenderingValueConverter.ConvertSourceToIntermediate(publishedElement, propertyType!, sourceValueHtml, false);
            var richTextEditorIntermediateValue = intermediateValue as IRichTextEditorIntermediateValue;

            // The callback sees the markup as saved, so its images still have data-udi
            var markup = richTextEditorIntermediateValue!.Markup;
            if (processMarkup != null)
            {
                markup = await processMarkup(markup) ?? string.Empty;
            }

            var source = this.ConvertImgToResponsiveInternal(markup, generateLqip, removeStyleAttribute, renderPicture: renderPicture, pictureSources: pictureSources);

            var slimsyRichTextEditorIntermediateValue = new RichTextEditorIntermediateValue()
            {
                Markup = source,
                RichTextBlockModel = richTextEditorIntermediateValue.RichTextBlockModel
            };

            var objectValue = this._rteBlockRenderingValueConverter.ConvertIntermediateToObject(null!, propertyType!, 0, slimsyRichTextEditorIntermediateValue, false);
            return (objectValue as IHtmlEncodedString) ?? new HtmlEncodedString("");
        }

        /// <summary>
        /// Convert img to img srcset, extracts width and height from querystrings
        /// </summary>
        /// <param name="publishedContent"></param>
        /// <param name="propertyAlias">Alias of the TinyMce property</param>
        /// <param name="generateLqip">Set to true if you want LQIP markup to be generated</param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by TinyMce to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <returns>HTML Markup</returns>
        public IHtmlEncodedString ConvertImgToResponsive(IPublishedContent publishedContent, string propertyAlias, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null)
        {
            var sourceValue = publishedContent.GetProperty(propertyAlias)?.GetSourceValue();
            var propertyType = publishedContent.GetProperty(propertyAlias)?.PropertyType;
            return sourceValue != null ?
                this.ConvertImgToResponsive(publishedContent, sourceValue.ToString() ?? "", propertyType, generateLqip, removeStyleAttribute, renderPicture, pictureSources) :
                new HtmlEncodedString("");
        }

        /// <summary>
        /// Convert img to img srcset, extracts width and height from querystrings
        /// </summary>
        /// <param name="publishedElement"></param>
        /// <param name="propertyAlias">Alias of the TinyMce property</param>
        /// <param name="generateLqip">Set to true if you want LQIP markup to be generated</param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by TinyMce to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <returns>HTML Markup</returns>
        public IHtmlEncodedString ConvertImgToResponsive(IPublishedElement publishedElement, string propertyAlias, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null)
        {
            var sourceValue = publishedElement.GetProperty(propertyAlias)?.GetSourceValue();
            var propertyType = publishedElement.GetProperty(propertyAlias)?.PropertyType;

            return sourceValue != null ?
                this.ConvertImgToResponsive(publishedElement, sourceValue.ToString() ?? "", propertyType, generateLqip, removeStyleAttribute, renderPicture, pictureSources) :
                new HtmlEncodedString("");
        }

        /// <summary>
        /// Convert img to img srcset, extracts width and height from querystrings, first letting <paramref name="processMarkup"/> change
        /// the property's saved markup. Use this to combine Slimsy with another helper that needs the saved markup, e.g. one that adds
        /// a credit or caption to each image.
        /// </summary>
        /// <remarks>
        /// The callback runs before Slimsy converts the images, so it receives the markup as the rich text editor saved it and its
        /// images still have their data-udi attributes. Slimsy then converts the images in the markup the callback returns, which
        /// removes data-udi, and finally Umbraco renders it (links, image URLs and blocks). With a null callback the result is the
        /// same as ConvertImgToResponsive.
        /// </remarks>
        /// <param name="publishedContent"></param>
        /// <param name="propertyAlias">Alias of the rich text property</param>
        /// <param name="generateLqip">Set to true if you want LQIP markup to be generated</param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by the rich text editor to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <param name="processMarkup">Changes the saved markup before Slimsy converts its images; null for none</param>
        /// <returns>HTML Markup</returns>
        public Task<IHtmlEncodedString> ConvertImgToResponsiveAsync(IPublishedContent publishedContent, string propertyAlias, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null, Func<string, Task<string>>? processMarkup = null)
        {
            return this.ConvertImgToResponsiveAsync((IPublishedElement)publishedContent, propertyAlias, generateLqip, removeStyleAttribute, renderPicture, pictureSources, processMarkup);
        }

        /// <summary>
        /// Convert img to img srcset, extracts width and height from querystrings, first letting <paramref name="processMarkup"/> change
        /// the property's saved markup. Use this to combine Slimsy with another helper that needs the saved markup, e.g. one that adds
        /// a credit or caption to each image.
        /// </summary>
        /// <remarks>
        /// The callback runs before Slimsy converts the images, so it receives the markup as the rich text editor saved it and its
        /// images still have their data-udi attributes. Slimsy then converts the images in the markup the callback returns, which
        /// removes data-udi, and finally Umbraco renders it (links, image URLs and blocks). With a null callback the result is the
        /// same as ConvertImgToResponsive.
        /// </remarks>
        /// <param name="publishedElement"></param>
        /// <param name="propertyAlias">Alias of the rich text property</param>
        /// <param name="generateLqip">Set to true if you want LQIP markup to be generated</param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by the rich text editor to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <param name="processMarkup">Changes the saved markup before Slimsy converts its images; null for none</param>
        /// <returns>HTML Markup</returns>
        public async Task<IHtmlEncodedString> ConvertImgToResponsiveAsync(IPublishedElement publishedElement, string propertyAlias, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null, Func<string, Task<string>>? processMarkup = null)
        {
            var sourceValue = publishedElement.GetProperty(propertyAlias)?.GetSourceValue();
            var propertyType = publishedElement.GetProperty(propertyAlias)?.PropertyType;

            return sourceValue != null ?
                await this.ConvertImgToResponsiveAsync(publishedElement, sourceValue.ToString() ?? "", propertyType, generateLqip, removeStyleAttribute, renderPicture, pictureSources, processMarkup) :
                new HtmlEncodedString("");
        }

        #endregion

    }

    public class RichTextEditorIntermediateValue : IRichTextEditorIntermediateValue
    {
        public required string Markup { get; set; }

        public required RichTextBlockModel? RichTextBlockModel { get; set; }
    }
}
