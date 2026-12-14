namespace Slimsy.Extensions
{
    using Microsoft.AspNetCore.Html;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.Mvc.Rendering;
    using Microsoft.Extensions.DependencyInjection;
    using Slimsy.Models;
    using Slimsy.Services;
    using Umbraco.Cms.Core;
    using Umbraco.Cms.Core.Models;
    using Umbraco.Cms.Core.Models.PublishedContent;
    using Umbraco.Cms.Core.Strings;
    using Umbraco.Cms.Core.DependencyInjection;

    public static class SlimsyExtensions
    {
        private static SlimsyService SlimsyService { get; } = StaticServiceProvider.Instance.GetRequiredService<SlimsyService>();

        #region Generate Crop

        /// <summary>
        /// Generate SrcSet markup based on a width and height for the image cropped around the focal point
        /// </summary>
        /// <param name="urlHelper"></param>
        /// <param name="publishedContent"></param>
        /// <param name="width"></param>
        /// <param name="height"></param>
        /// <param name="propertyAlias"></param>
        /// <param name="quality">Default is 90</param>
        /// <param name="outputFormat"></param>
        /// <param name="furtherOptions"></param>
        /// <returns>Url</returns>
        public static IHtmlContent GetSrcSetUrls(this IUrlHelper urlHelper, IPublishedContent publishedContent, int width, int height, string propertyAlias = Constants.Conventions.Media.File, int quality = 90, string outputFormat = "", string furtherOptions = "")
        {
            return SlimsyService.GetSrcSetUrls(publishedContent, width, height, propertyAlias, quality, outputFormat, furtherOptions);
        }

        /// <summary>
        /// Generate SrcSet markup based on a width and height for the image cropped around the focal point
        /// </summary>
        /// <param name="urlHelper"></param>
        /// <param name="mediaWithCrops"></param>
        /// <param name="width"></param>
        /// <param name="height"></param>
        /// <param name="propertyAlias"></param>
        /// <param name="quality">Default is 90</param>
        /// <param name="outputFormat"></param>
        /// <param name="furtherOptions"></param>
        /// <returns>Url</returns>
        public static IHtmlContent GetSrcSetUrls(this IUrlHelper urlHelper, MediaWithCrops mediaWithCrops, int width, int height, string propertyAlias = Constants.Conventions.Media.File, int quality = 90, string? outputFormat = "", string? furtherOptions = "")
        {
            return SlimsyService.GetSrcSetUrls(mediaWithCrops, width, height, propertyAlias, quality, outputFormat, furtherOptions);
        }

        /// <summary>
        /// Generate SrcSet attribute value based on a width and height for the image cropped using a specific mode and using a specific image cropper property alias, output format and optional quality
        /// </summary>
        /// <param name="urlHelper"></param>
        /// <param name="publishedContent"></param>
        /// <param name="width"></param>
        /// <param name="height"></param>
        /// <param name="propertyAlias"></param>
        /// <param name="imageCropMode"></param>
        /// <param name="imageCropAnchor"></param>
        /// <param name="quality">Default is 90</param>
        /// <param name="outputFormat"></param>
        /// <param name="furtherOptions"></param>
        /// <returns>Url of image</returns>
        public static IHtmlContent GetSrcSetUrls(this IUrlHelper urlHelper, IPublishedContent publishedContent, int width, int height, ImageCropMode imageCropMode, string propertyAlias = Constants.Conventions.Media.File, ImageCropAnchor imageCropAnchor = ImageCropAnchor.Center, int quality = 90, string outputFormat = "", string furtherOptions = "")
        {
            return SlimsyService.GetSrcSetUrls(publishedContent, width, height, imageCropMode, imageCropAnchor,
                propertyAlias, quality, outputFormat, furtherOptions);
        }

        /// <summary>
        /// Generate SrcSet markup based on a width and height for the image passing in a ratio for the image
        /// </summary>
        /// <param name="urlHelper"></param>
        /// <param name="publishedContent"></param>
        /// <param name="aspectRatio"></param>
        /// <param name="propertyAlias"></param>
        /// <param name="quality">Default is 90</param>
        /// <param name="outputFormat"></param>
        /// <param name="furtherOptions"></param>
        /// <returns>HTML Markup</returns>
        public static IHtmlContent GetSrcSetUrls(this IUrlHelper urlHelper, IPublishedContent publishedContent, AspectRatio aspectRatio, string propertyAlias = Constants.Conventions.Media.File, int quality = 90, string outputFormat = "", string furtherOptions = "")
        {
            return SlimsyService.GetSrcSetUrls(publishedContent, aspectRatio, propertyAlias, quality, outputFormat, furtherOptions);
        }

        #endregion

        #region Pre defined crops

        /// <summary>
        /// Get SrcSet based on a predefined crop
        /// </summary>
        /// <param name="urlHelper"></param>
        /// <param name="publishedContent"></param>
        /// <param name="cropAlias"></param>
        /// <param name="propertyAlias"></param>
        /// <param name="quality"></param>
        /// <param name="outputFormat"></param>
        /// <param name="furtherOptions"></param>
        /// <returns>HTML Markup</returns>
        public static IHtmlContent GetSrcSetUrls(this IUrlHelper urlHelper, IPublishedContent publishedContent, string cropAlias, string propertyAlias = Constants.Conventions.Media.File, int quality = 90, string outputFormat = "", string furtherOptions = "")
        {
            return SlimsyService.GetSrcSetUrls(publishedContent, cropAlias, propertyAlias, quality, outputFormat, furtherOptions);
        }

        public static IHtmlContent GetSrcSetUrls(this IUrlHelper urlHelper, MediaWithCrops mediaWithCrops, string cropAlias, string propertyAlias = Constants.Conventions.Media.File, int quality = 90, string outputFormat = "", string furtherOptions = "")
        {
            return SlimsyService.GetSrcSetUrls(mediaWithCrops, cropAlias, propertyAlias, quality, outputFormat, furtherOptions);
        }

        #endregion

        #region Html Helpers

        /// <summary>
        /// Convert img to img srcset, extracts width and height from querystrings
        /// </summary>
        /// <param name="htmlHelper"></param>
        /// <param name="sourceValueHtml">This html value should be the source value from an Umbraco property or a raw grid RTE value</param>
        /// <param name="generateLqip"></param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by TinyMce to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <returns>HTML Markup</returns>
        //public static IHtmlEncodedString ConvertImgToResponsive(this IHtmlHelper htmlHelper, string sourceValueHtml, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null)
        //{
        //    return SlimsyService.ConvertImgToResponsive(sourceValueHtml, generateLqip, removeStyleAttribute, renderPicture, pictureSources);
        //}

        /// <summary>
        /// Convert img to img srcset, extracts width and height from querystrings
        /// </summary>
        /// <param name="htmlHelper"></param>
        /// <param name="publishedContent"></param>
        /// <param name="propertyAlias">Alias of the TinyMce property</param>
        /// <param name="generateLqip">Set to true if you want LQIP markup to be generated</param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by TinyMce to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <returns>HTML Markup</returns>
        public static IHtmlEncodedString ConvertImgToResponsive(this IHtmlHelper htmlHelper, IPublishedContent publishedContent, string propertyAlias, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null)
        {
            return SlimsyService.ConvertImgToResponsive(publishedContent, propertyAlias, generateLqip, removeStyleAttribute, renderPicture, pictureSources);
        }


        /// <summary>
        /// Convert img to img srcset, extracts width and height from querystrings
        /// </summary>
        /// <param name="htmlHelper"></param>
        /// <param name="publishedContent"></param>
        /// <param name="propertyAlias">Alias of the TinyMce property</param>
        /// <param name="generateLqip">Set to true if you want LQIP markup to be generated</param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by TinyMce to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <returns>HTML Markup</returns>
        public static IHtmlEncodedString? ConvertImgToResponsive(this IHtmlHelper htmlHelper, PublishedContentWrapped publishedContent, string propertyAlias, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null)
        {
            return htmlHelper.ConvertImgToResponsive(publishedContent.Unwrap(), propertyAlias, generateLqip, removeStyleAttribute, renderPicture, pictureSources);
        }

        /// <summary>
        /// Convert img to img srcset, extracts width and height from querystrings
        /// </summary>
        /// <param name="htmlHelper"></param>
        /// <param name="publishedElement"></param>
        /// <param name="propertyAlias">Alias of the TinyMce property</param>
        /// <param name="generateLqip">Set to true if you want LQIP markup to be generated</param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by TinyMce to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <returns>HTML Markup</returns>
        public static IHtmlEncodedString? ConvertImgToResponsive(this IHtmlHelper htmlHelper, IPublishedElement publishedElement, string propertyAlias, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null)
        {
            return SlimsyService.ConvertImgToResponsive(publishedElement, propertyAlias, generateLqip, removeStyleAttribute, renderPicture, pictureSources);
        }

        /// <summary>
        /// Convert img to img srcset, extracts width and height from querystrings
        /// </summary>
        /// <param name="htmlHelper"></param>
        /// <param name="publishedElement"></param>
        /// <param name="propertyAlias">Alias of the TinyMce property</param>
        /// <param name="generateLqip">Set to true if you want LQIP markup to be generated</param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by TinyMce to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <returns>HTML Markup</returns>
        public static IHtmlEncodedString? ConvertImgToResponsive(this IHtmlHelper htmlHelper, PublishedElementWrapped publishedElement, string propertyAlias, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null)
        {
            return htmlHelper.ConvertImgToResponsive(publishedElement.Unwrap(), propertyAlias, generateLqip, removeStyleAttribute, renderPicture, pictureSources);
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
        /// <param name="htmlHelper"></param>
        /// <param name="publishedContent"></param>
        /// <param name="propertyAlias">Alias of the rich text property</param>
        /// <param name="generateLqip">Set to true if you want LQIP markup to be generated</param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by the rich text editor to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <param name="processMarkup">Changes the saved markup before Slimsy converts its images; null for none</param>
        /// <returns>HTML Markup</returns>
        public static Task<IHtmlEncodedString> ConvertImgToResponsiveAsync(this IHtmlHelper htmlHelper, IPublishedContent publishedContent, string propertyAlias, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null, Func<string, Task<string>>? processMarkup = null)
        {
            return SlimsyService.ConvertImgToResponsiveAsync(publishedContent, propertyAlias, generateLqip, removeStyleAttribute, renderPicture, pictureSources, processMarkup);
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
        /// <param name="htmlHelper"></param>
        /// <param name="publishedContent"></param>
        /// <param name="propertyAlias">Alias of the rich text property</param>
        /// <param name="generateLqip">Set to true if you want LQIP markup to be generated</param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by the rich text editor to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <param name="processMarkup">Changes the saved markup before Slimsy converts its images; null for none</param>
        /// <returns>HTML Markup</returns>
        public static Task<IHtmlEncodedString> ConvertImgToResponsiveAsync(this IHtmlHelper htmlHelper, PublishedContentWrapped publishedContent, string propertyAlias, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null, Func<string, Task<string>>? processMarkup = null)
        {
            return htmlHelper.ConvertImgToResponsiveAsync(publishedContent.Unwrap(), propertyAlias, generateLqip, removeStyleAttribute, renderPicture, pictureSources, processMarkup);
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
        /// <param name="htmlHelper"></param>
        /// <param name="publishedElement"></param>
        /// <param name="propertyAlias">Alias of the rich text property</param>
        /// <param name="generateLqip">Set to true if you want LQIP markup to be generated</param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by the rich text editor to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <param name="processMarkup">Changes the saved markup before Slimsy converts its images; null for none</param>
        /// <returns>HTML Markup</returns>
        public static Task<IHtmlEncodedString> ConvertImgToResponsiveAsync(this IHtmlHelper htmlHelper, IPublishedElement publishedElement, string propertyAlias, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null, Func<string, Task<string>>? processMarkup = null)
        {
            return SlimsyService.ConvertImgToResponsiveAsync(publishedElement, propertyAlias, generateLqip, removeStyleAttribute, renderPicture, pictureSources, processMarkup);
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
        /// <param name="htmlHelper"></param>
        /// <param name="publishedElement"></param>
        /// <param name="propertyAlias">Alias of the rich text property</param>
        /// <param name="generateLqip">Set to true if you want LQIP markup to be generated</param>
        /// <param name="removeStyleAttribute">If you don't want the inline style attribute added by the rich text editor to render</param>
        /// <param name="renderPicture"></param>
        /// <param name="pictureSources"></param>
        /// <param name="processMarkup">Changes the saved markup before Slimsy converts its images; null for none</param>
        /// <returns>HTML Markup</returns>
        public static Task<IHtmlEncodedString> ConvertImgToResponsiveAsync(this IHtmlHelper htmlHelper, PublishedElementWrapped publishedElement, string propertyAlias, bool generateLqip = true, bool removeStyleAttribute = true, bool renderPicture = false, string[]? pictureSources = null, Func<string, Task<string>>? processMarkup = null)
        {
            return htmlHelper.ConvertImgToResponsiveAsync(publishedElement.Unwrap(), propertyAlias, generateLqip, removeStyleAttribute, renderPicture, pictureSources, processMarkup);
        }
        #endregion

        /// <summary>
        /// When a crop call carries an explicit non-center anchor (rmode=crop&amp;ranchor=..., ours or the caller's) remove the focal point (rxy) Umbraco core adds,
        /// ImageSharp prefers rxy over ranchor so it would otherwise override the anchor
        /// </summary>
        internal static string? StripFocalPointWhenAnchored(this string? src, bool anchored)
        {
            if (!anchored || string.IsNullOrEmpty(src))
            {
                return src;
            }

            // split into path, query and fragment so only whole query parameters are inspected or removed
            var fragmentIndex = src.IndexOf('#');
            var fragment = fragmentIndex >= 0 ? src[fragmentIndex..] : string.Empty;
            var withoutFragment = fragmentIndex >= 0 ? src[..fragmentIndex] : src;

            var queryIndex = withoutFragment.IndexOf('?');
            if (queryIndex < 0)
            {
                return src;
            }

            var path = withoutFragment[..queryIndex];
            var parameters = withoutFragment[(queryIndex + 1)..].Split('&');

            string Key(string parameter)
            {
                var equals = parameter.IndexOf('=');
                return equals >= 0 ? parameter[..equals] : parameter;
            }

            // an anchor only overrides the focal point when it is not center
            var cropsWithAnchor = parameters.Any(p => string.Equals(p, "rmode=crop", StringComparison.OrdinalIgnoreCase))
                && parameters.Any(p => string.Equals(Key(p), "ranchor", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(p, "ranchor=center", StringComparison.OrdinalIgnoreCase));

            if (!cropsWithAnchor)
            {
                return src;
            }

            var kept = parameters.Where(p => !string.Equals(Key(p), "rxy", StringComparison.OrdinalIgnoreCase)).ToArray();
            var query = string.Join("&", kept);

            return (query.Length > 0 ? $"{path}?{query}" : path) + fragment;
        }

        internal static string? AdditionalProcess(this string? Src, string? forceRefresh, bool encodeCommas)
        {

            if (encodeCommas && Src != null)
            {
                Src = Src.Replace(",", "%2C");
            }

            if (!string.IsNullOrEmpty(forceRefresh))
            {
                Src = $"{Src}&r={forceRefresh}";
            }

            return Src;
        }
    }
}
