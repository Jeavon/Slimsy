using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Slimsy.Configuration;
using Slimsy.Enums;
using Slimsy.Extensions;
using Slimsy.Services;

using Umbraco.Cms.Core.Models;

using static Slimsy.Tests.TagHelperTestHarness;

namespace Slimsy.Tests
{
    public class SlimsyServiceTests
    {
        // Fake media is 2000x1500, options default to WidthStep 160 / MaxWidth 960 (see TagHelperTestHarness.DefaultOptions)
        private static readonly int[] DefaultSteps = { 160, 320, 480, 640, 800, 960 };

        private static string[] Candidates(string srcset) =>
            System.Net.WebUtility.HtmlDecode(srcset).Split(',', StringSplitOptions.RemoveEmptyEntries);

        private static int[] Widths(string srcset) =>
            Candidates(srcset).Select(c => int.Parse(c[(c.LastIndexOf(' ') + 1)..^1])).ToArray();

        private static string Param(string url, string name)
        {
            // tolerate a trailing srcset descriptor, e.g. "...&format=webp 160w"
            url = url.Split(' ')[0];
            var query = System.Net.WebUtility.HtmlDecode(url[(url.IndexOf('?') + 1)..]);
            return query.Split('&').Select(p => p.Split('=')).Where(p => p[0] == name).Select(p => p[1]).FirstOrDefault() ?? string.Empty;
        }

        #region MimeType

        [Theory]
        [InlineData("jpg", "image/jpeg")]
        [InlineData("jpeg", "image/jpeg")]
        [InlineData("png", "image/png")]
        [InlineData("gif", "image/gif")]
        [InlineData("webp", "image/webp")]
        [InlineData("avif", "image/avif")]
        [InlineData("jxl", "image/jxl")]
        public void MimeType_KnownExtensions(string extension, string expected)
        {
            Assert.Equal(expected, SlimsyService.MimeType(extension));
        }

        [Theory]
        [InlineData("svg")]
        [InlineData("pdf")]
        [InlineData("")]
        public void MimeType_UnsupportedExtensions_ReturnNull(string extension)
        {
            Assert.Null(SlimsyService.MimeType(extension));
        }

        #endregion

        #region GetSrcSetUrls (width & height)

        [Fact]
        public void SrcSet_StepsByWidthStep_UpToMaxWidth()
        {
            var service = CreateService(DefaultOptions());

            var srcset = service.GetSrcSetUrls(CreateMedia(), 400, 300).ToString()!;

            Assert.Equal(DefaultSteps, Widths(srcset));
        }

        [Fact]
        public void SrcSet_StopsAtSourceWidth_WhenSmallerThanMaxWidth()
        {
            var options = DefaultOptions();
            options.MaxWidth = 5000;
            var service = CreateService(options);

            var widths = Widths(service.GetSrcSetUrls(CreateMedia(), 400, 300).ToString()!);

            // source image is 2000px wide
            Assert.Equal(1920, widths.Max());
        }

        [Fact]
        public void SrcSet_HeightFollowsRequestedRatio()
        {
            var service = CreateService(DefaultOptions());

            var candidates = Candidates(service.GetSrcSetUrls(CreateMedia(), 400, 300).ToString()!);

            Assert.All(candidates, c =>
            {
                var url = c.Split(' ')[0];
                var w = int.Parse(Param(url, "width"));
                Assert.Equal((int)Math.Round(w * 0.75m), int.Parse(Param(url, "height")));
            });
        }

        [Fact]
        public void SrcSet_UsesDefaultQuality_WhenNoneGiven()
        {
            var service = CreateService(DefaultOptions());

            var candidates = Candidates(service.GetSrcSetUrls(CreateMedia(), 400, 300).ToString()!);

            Assert.All(candidates, c => Assert.Equal("90", Param(c, "quality")));
        }

        [Fact]
        public void SrcSet_UsesSuppliedQuality()
        {
            var service = CreateService(DefaultOptions());

            var candidates = Candidates(service.GetSrcSetUrls(CreateMedia(), 400, 300, quality: 55).ToString()!);

            Assert.All(candidates, c => Assert.Equal("55", Param(c, "quality")));
        }

        [Fact]
        public void SrcSet_AppendsOutputFormat()
        {
            var service = CreateService(DefaultOptions());

            var candidates = Candidates(service.GetSrcSetUrls(CreateMedia(), 400, 300, outputFormat: "webp").ToString()!);

            Assert.All(candidates, c => Assert.Equal("webp", Param(c, "format")));
        }

        [Fact]
        public void SrcSet_FallsBackToConfiguredFormat_WhenNoOutputFormat()
        {
            var service = CreateService(DefaultOptions());

            var candidates = Candidates(service.GetSrcSetUrls(CreateMedia(), 400, 300).ToString()!);

            Assert.All(candidates, c => Assert.Equal("jpg", Param(c, "format")));
        }

        [Fact]
        public void SrcSet_OutputIsHtmlEncoded()
        {
            var service = CreateService(DefaultOptions());

            var srcset = service.GetSrcSetUrls(CreateMedia(), 400, 300).ToString()!;

            Assert.DoesNotContain("&width", srcset.Replace("&amp;width", string.Empty));
            Assert.Contains("&amp;", srcset);
        }

        [Fact]
        public void SrcSet_UseCropAsSrc_InsertsExactWidthCandidate()
        {
            var options = DefaultOptions();
            options.UseCropAsSrc = true;
            var service = CreateService(options);

            // 400 is not a multiple of the 160 step so it should be added as an extra candidate
            var widths = Widths(service.GetSrcSetUrls(CreateMedia(), 400, 300).ToString()!);

            Assert.Contains(400, widths);
            Assert.Equal(DefaultSteps.Length + 1, widths.Length);
        }

        [Fact]
        public void SrcSet_UseCropAsSrc_Off_DoesNotInsertExactWidth()
        {
            var service = CreateService(DefaultOptions());

            Assert.DoesNotContain(400, Widths(service.GetSrcSetUrls(CreateMedia(), 400, 300).ToString()!));
        }

        [Fact]
        public void SrcSet_WidthStepOption_ChangesCandidates()
        {
            var options = DefaultOptions();
            options.WidthStep = 320;
            var service = CreateService(options);

            Assert.Equal(new[] { 320, 640, 960 }, Widths(service.GetSrcSetUrls(CreateMedia(), 400, 300).ToString()!));
        }

        #endregion

        [Fact]
        public void SrcSet_WidthOnly_OmitsHeightParameter()
        {
            var service = CreateService(DefaultOptions());

            var srcset = service.GetSrcSetUrls(CreateMedia(), 400, 0).ToString()!;

            Assert.Equal(DefaultSteps, Widths(srcset));
            Assert.DoesNotContain("height=", srcset);
        }

        [Fact]
        public void SrcSet_WidthOnly_UseCropAsSrc_OmitsHeightParameter()
        {
            var options = DefaultOptions();
            options.UseCropAsSrc = true;
            var service = CreateService(options);

            var srcset = service.GetSrcSetUrls(CreateMedia(), 400, 0).ToString()!;

            Assert.Contains(400, Widths(srcset));
            Assert.DoesNotContain("height=", srcset);
        }

        [Fact]
        public void CropUrl_ZeroDimensions_AreOmitted()
        {
            var service = CreateService(DefaultOptions());

            var url = service.GetCropUrl(CreateMedia(), 400, 0, htmlEncode: false).ToString()!;

            Assert.Equal("400", Param(url, "width"));
            Assert.DoesNotContain("height=", url);
        }

        #region GetSrcSetUrls (crop alias)

        [Fact]
        public void CropSrcSet_UsesCropRatioForHeight()
        {
            var service = CreateService(DefaultOptions());
            var media = CreateMedia(Crop("wide", 2100, 900));

            var candidates = Candidates(service.GetSrcSetUrls(media, "wide").ToString()!);

            Assert.Equal(DefaultSteps, Widths(service.GetSrcSetUrls(media, "wide").ToString()!));
            Assert.All(candidates, c =>
            {
                var url = c.Split(' ')[0];
                var w = int.Parse(Param(url, "width"));
                Assert.Equal((int)Math.Round(w * (900m / 2100m)), int.Parse(Param(url, "height")));
            });
        }

        [Fact]
        public void CropSrcSet_UnknownCrop_ReturnsEmpty()
        {
            var service = CreateService(DefaultOptions());

            Assert.Equal(string.Empty, service.GetSrcSetUrls(CreateMedia(Crop("wide", 2100, 900)), "nope").ToString());
        }

        [Fact]
        public void CropSrcSet_StartingWidth_SkipsSmallerSteps()
        {
            var service = CreateService(DefaultOptions());
            var media = CreateMedia(Crop("wide", 2100, 900));

            var widths = Widths(service.GetSrcSetUrls(media, "wide", startingWidth: 480).ToString()!);

            Assert.Equal(new[] { 480, 640, 800, 960 }, widths);
        }

        [Fact]
        public void CropSrcSet_MaxWidth_CapsCandidates()
        {
            var service = CreateService(DefaultOptions());
            var media = CreateMedia(Crop("wide", 2100, 900));

            var widths = Widths(service.GetSrcSetUrls(media, "wide", maxWidth: 480).ToString()!);

            Assert.Equal(new[] { 160, 320, 480 }, widths);
        }

        [Fact]
        public void CropSrcSet_StartingWidthAboveMaxWidth_StillRendersOneCandidate()
        {
            var service = CreateService(DefaultOptions());
            var media = CreateMedia(Crop("wide", 2100, 900));

            var widths = Widths(service.GetSrcSetUrls(media, "wide", startingWidth: 1000, maxWidth: 320).ToString()!);

            Assert.Equal(new[] { 320 }, widths);
        }

        #endregion

        #region GetCropUrl options

        [Fact]
        public void CropUrl_AutoOrient_AppendsParameter()
        {
            var options = DefaultOptions();
            options.AutoOrient = true;
            var service = CreateService(options);

            var url = service.GetCropUrl(CreateMedia(), 400, 300).ToString()!;

            Assert.Contains("autoorient=true", url);
        }

        [Fact]
        public void CropUrl_AutoOrient_Off_OmitsParameter()
        {
            var service = CreateService(DefaultOptions());

            Assert.DoesNotContain("autoorient", service.GetCropUrl(CreateMedia(), 400, 300).ToString()!);
        }

        [Fact]
        public void CropUrl_AppendSourceDimensions_AddsSourceWidthAndHeight()
        {
            var options = DefaultOptions();
            options.AppendSourceDimensions = true;
            var service = CreateService(options);

            var url = service.GetCropUrl(CreateMedia(), 400, 300).ToString()!;

            Assert.Contains("sourceWidth=2000", url);
            Assert.Contains("sourceHeight=1500", url);
        }

        [Fact]
        public void CropUrl_HtmlEncodesByDefault_AndCanBeDisabled()
        {
            var options = DefaultOptions();
            options.AutoOrient = true;
            var service = CreateService(options);
            var media = CreateMedia();

            Assert.Contains("&amp;", service.GetCropUrl(media, 400, 300).ToString()!);
            Assert.DoesNotContain("&amp;", service.GetCropUrl(media, 400, 300, htmlEncode: false).ToString()!);
        }

        [Fact]
        public void CropUrl_UnknownCropAlias_ReturnsEmpty()
        {
            var service = CreateService(DefaultOptions());

            Assert.Equal(string.Empty, service.GetCropUrl(CreateMedia(Crop("wide", 2100, 900)), cropAlias: "nope").ToString());
        }

        [Fact]
        public void CropUrl_UseCropDimensions_UsesCropSize()
        {
            var service = CreateService(DefaultOptions());

            var url = service.GetCropUrl(CreateMedia(Crop("wide", 2100, 900)), cropAlias: "wide", useCropDimensions: true, htmlEncode: false).ToString()!;

            Assert.Equal("2100", Param(url, "width"));
            Assert.Equal("900", Param(url, "height"));
        }

        #endregion

        #region Crop anchor (rmode / ranchor)

        private static string CropUrl(SlimsyService service, MediaWithCrops media, ImageCropMode? mode, ImageCropAnchor? anchor) =>
            System.Net.WebUtility.HtmlDecode(service.GetCropUrl(media, 400, 300, imageCropMode: mode, imageCropAnchor: anchor).ToString()!);

        [Theory]
        [InlineData(ImageCropMode.Crop, ImageCropAnchor.TopLeft, "topleft")]
        [InlineData(null, ImageCropAnchor.BottomRight, "bottomright")]
        [InlineData(ImageCropMode.Crop, ImageCropAnchor.Top, "top")]
        public void GetCropUrl_CropWithAnchor_EmitsRmodeAndRanchor(ImageCropMode? mode, ImageCropAnchor anchor, string expected)
        {
            var url = CropUrl(CreateService(DefaultOptions()), CreateMedia(), mode, anchor);

            Assert.Equal("crop", Param(url, "rmode"));
            Assert.Equal(expected, Param(url, "ranchor"));
        }

        [Fact]
        public void GetCropUrl_CropWithCenterOrNoAnchor_EmitsNothingExtra()
        {
            var service = CreateService(DefaultOptions());

            foreach (var anchor in new ImageCropAnchor?[] { null, ImageCropAnchor.Center })
            {
                var url = CropUrl(service, CreateMedia(), ImageCropMode.Crop, anchor);
                Assert.Equal(string.Empty, Param(url, "rmode"));
                Assert.Equal(string.Empty, Param(url, "ranchor"));
            }
        }

        [Fact]
        public void GetCropUrl_CropWithAnchor_AnchorWinsOverFocalPoint()
        {
            var media = CreateMedia(new ImageCropperValue.ImageCropperFocalPoint { Left = 0.2m, Top = 0.3m });
            var url = CropUrl(CreateService(DefaultOptions()), media, ImageCropMode.Crop, ImageCropAnchor.TopLeft);

            Assert.Equal("topleft", Param(url, "ranchor"));
            Assert.Equal(string.Empty, Param(url, "rxy"));
        }

        [Theory]
        [InlineData("/a.jpg?rmode=crop&ranchor=topleft&rxy=0.2,0.3&width=4", "/a.jpg?rmode=crop&ranchor=topleft&width=4")]
        [InlineData("/a.jpg?width=4&rxy=0.2,0.3&rmode=crop&ranchor=top", "/a.jpg?width=4&rmode=crop&ranchor=top")]
        [InlineData("/a.jpg?width=4&rmode=crop&ranchor=top&rxy=0.2,0.3", "/a.jpg?width=4&rmode=crop&ranchor=top")]
        [InlineData("/a.jpg?width=4&rxy=0.2,0.3", "/a.jpg?width=4&rxy=0.2,0.3")]
        [InlineData("/a.jpg?rmode=pad&note=rmode=crop&ranchor=top&rxy=0.2,0.3", "/a.jpg?rmode=pad&note=rmode=crop&ranchor=top&rxy=0.2,0.3")]
        [InlineData("/a.jpg?rmode=crop&ranchor=top&rxy=0.2,0.3#preview", "/a.jpg?rmode=crop&ranchor=top#preview")]
        [InlineData("/a.jpg?rmode=crop&ranchor=top&myrxy=1&rxy=0.2,0.3", "/a.jpg?rmode=crop&ranchor=top&myrxy=1")]
        public void StripFocalPointWhenAnchored_RemovesRxyOnlyWhenAnchored(string input, string expected)
        {
            Assert.Equal(expected, input.StripFocalPointWhenAnchored(true));
        }

        [Fact]
        public void GetCropUrl_CropAlias_IgnoresAnchor()
        {
            var service = CreateService(DefaultOptions());
            var url = System.Net.WebUtility.HtmlDecode(service.GetCropUrl(CreateMedia(Crop("wide", 2100, 900)), 400, 300, cropAlias: "wide", imageCropMode: ImageCropMode.Crop, imageCropAnchor: ImageCropAnchor.TopLeft).ToString()!);

            Assert.Equal(string.Empty, Param(url, "ranchor"));
        }

        [Fact]
        public void GetCropUrl_PadWithAnchor_SlimsyAddsNothing()
        {
            var url = CropUrl(CreateService(DefaultOptions()), CreateMedia(), ImageCropMode.Pad, ImageCropAnchor.TopLeft);

            // Slimsy adds nothing for non-Crop modes, Umbraco core owns those
            Assert.DoesNotContain("rmode=crop", url);
        }

        [Fact]
        public void GetCropUrl_UnrelatedOptionContainingRanchor_DoesNotSuppressAnchor()
        {
            var service = CreateService(DefaultOptions());
            var url = System.Net.WebUtility.HtmlDecode(service.GetCropUrl(CreateMedia(), 400, 300, imageCropMode: ImageCropMode.Crop, imageCropAnchor: ImageCropAnchor.TopLeft, furtherOptions: "&custom_ranchor=bottom").ToString()!);

            Assert.Equal("topleft", Param(url, "ranchor"));
            Assert.Equal("crop", Param(url, "rmode"));
        }

        [Fact]
        public void GetCropUrl_UrlWithoutCropperValue_CoreWritesAnchorOnceWithoutDuplicateKeys()
        {
            var service = CreateService(DefaultOptions());
            var url = System.Net.WebUtility.HtmlDecode(service.GetCropUrl("/media/test/image.jpg", 400, 300, imageCropMode: ImageCropMode.Crop, imageCropAnchor: ImageCropAnchor.TopLeft).ToString()!);

            // core's no-cropper branch writes rmode/ranchor itself (the fake generator throws on duplicate keys like the real one)
            Assert.Single(url.Split('&', '?'), p => p.StartsWith("ranchor="));
            Assert.Single(url.Split('&', '?'), p => p.StartsWith("rmode="));
        }

        [Fact]
        public void GetCropUrl_CropWithCenterAnchor_KeepsFocalPoint()
        {
            var media = CreateMedia(new ImageCropperValue.ImageCropperFocalPoint { Left = 0.2m, Top = 0.3m });
            var url = CropUrl(CreateService(DefaultOptions()), media, ImageCropMode.Crop, ImageCropAnchor.Center);

            Assert.NotEqual(string.Empty, Param(url, "rxy"));
            Assert.Equal(string.Empty, Param(url, "ranchor"));
        }

        [Fact]
        public void GetCropUrl_CropAliasWithFocalPoint_KeepsFocalPointAndIgnoresAnchor()
        {
            var media = CreateMedia(new ImageCropperValue.ImageCropperFocalPoint { Left = 0.2m, Top = 0.3m }, Crop("wide", 2100, 900));
            var service = CreateService(DefaultOptions());
            var url = System.Net.WebUtility.HtmlDecode(service.GetCropUrl(media, 400, 300, cropAlias: "wide", imageCropMode: ImageCropMode.Crop, imageCropAnchor: ImageCropAnchor.TopLeft).ToString()!);

            Assert.Equal(string.Empty, Param(url, "ranchor"));
        }

        [Fact]
        public void GetCropUrl_UrlWithCropperJson_CropWithAnchor_EmitsAnchor()
        {
            var service = CreateService(DefaultOptions());
            var url = System.Net.WebUtility.HtmlDecode(service.GetCropUrl("/media/test/image.jpg", 400, 300, imageCropperValue: "{\"src\":\"/media/test/image.jpg\"}", imageCropMode: ImageCropMode.Crop, imageCropAnchor: ImageCropAnchor.TopLeft).ToString()!);

            Assert.Equal("topleft", Param(url, "ranchor"));
        }

        [Fact]
        public void GetCropUrl_CallerSuppliedRmodeCrop_StillGetsAnchor()
        {
            var service = CreateService(DefaultOptions());
            var url = System.Net.WebUtility.HtmlDecode(service.GetCropUrl(CreateMedia(), 400, 300, imageCropMode: ImageCropMode.Crop, imageCropAnchor: ImageCropAnchor.TopLeft, furtherOptions: "&rmode=crop").ToString()!);

            Assert.Equal("topleft", Param(url, "ranchor"));
            Assert.Single(url.Split('&', '?'), p => p.StartsWith("rmode="));
        }

        [Fact]
        public void GetCropUrl_CallerSuppliedRanchor_WinsOverFocalPoint()
        {
            var media = CreateMedia(new ImageCropperValue.ImageCropperFocalPoint { Left = 0.2m, Top = 0.3m });
            var service = CreateService(DefaultOptions());
            var url = System.Net.WebUtility.HtmlDecode(service.GetCropUrl(media, 400, 300, furtherOptions: "&rmode=crop&ranchor=bottom").ToString()!);

            Assert.Equal("bottom", Param(url, "ranchor"));
            Assert.Equal(string.Empty, Param(url, "rxy"));
        }

        [Fact]
        public void GetCropUrl_CallerSuppliedRanchorOnly_GetsRmodeCrop()
        {
            var service = CreateService(DefaultOptions());
            var url = System.Net.WebUtility.HtmlDecode(service.GetCropUrl(CreateMedia(), 400, 300, imageCropMode: ImageCropMode.Crop, imageCropAnchor: ImageCropAnchor.TopLeft, furtherOptions: "&ranchor=bottom").ToString()!);

            Assert.Equal("crop", Param(url, "rmode"));
            Assert.Equal("bottom", Param(url, "ranchor"));
        }

        [Fact]
        public void GetCropUrl_CallerSuppliedNonCropMode_IsRespected()
        {
            var service = CreateService(DefaultOptions());
            var url = System.Net.WebUtility.HtmlDecode(service.GetCropUrl(CreateMedia(), 400, 300, imageCropMode: ImageCropMode.Crop, imageCropAnchor: ImageCropAnchor.TopLeft, furtherOptions: "&rmode=pad").ToString()!);

            Assert.Equal("pad", Param(url, "rmode"));
            Assert.Equal(string.Empty, Param(url, "ranchor"));
        }

        [Fact]
        public void GetCropUrl_CallerSuppliedCenterRanchor_KeepsFocalPoint()
        {
            var media = CreateMedia(new ImageCropperValue.ImageCropperFocalPoint { Left = 0.2m, Top = 0.3m });
            var service = CreateService(DefaultOptions());
            var url = System.Net.WebUtility.HtmlDecode(service.GetCropUrl(media, 400, 300, furtherOptions: "&rmode=crop&ranchor=center").ToString()!);

            Assert.NotEqual(string.Empty, Param(url, "rxy"));
        }

        [Fact]
        public void GetCropUrl_CallerSuppliedRanchor_IsNotDuplicated()
        {
            var service = CreateService(DefaultOptions());
            var url = System.Net.WebUtility.HtmlDecode(service.GetCropUrl(CreateMedia(), 400, 300, imageCropMode: ImageCropMode.Crop, imageCropAnchor: ImageCropAnchor.TopLeft, furtherOptions: "&ranchor=bottom").ToString()!);

            Assert.Single(url.Split('&'), p => p.StartsWith("ranchor="));
            Assert.Equal("bottom", Param(url, "ranchor"));
        }

        [Fact]
        public void SrcSet_CropWithAnchor_EverySrcsetCandidateCarriesAnchor()
        {
            var service = CreateService(DefaultOptions());

            var srcset = service.GetSrcSetUrls(CreateMedia(), 400, 300, ImageCropAnchor.TopLeft).ToString()!;

            Assert.All(Candidates(srcset), c =>
            {
                Assert.Equal("crop", Param(c, "rmode"));
                Assert.Equal("topleft", Param(c, "ranchor"));
            });
        }

        [Fact]
        public void SrcSet_PublishedContentOverloadWithCropAndAnchor_EmitsAnchor()
        {
            var service = CreateService(DefaultOptions());

            var srcset = service.GetSrcSetUrls(CreateMedia(), 400, 300, ImageCropMode.Crop, ImageCropAnchor.BottomLeft).ToString()!;

            Assert.All(Candidates(srcset), c => Assert.Equal("bottomleft", Param(c, "ranchor")));
        }

        #endregion

        #region ConvertImgToResponsiveAsync

        private const string RichTextAlias = "bodyText";
        private static readonly Guid MediaKey = Guid.Parse("3c691534-f88c-405c-ad31-44c89d561ad1");
        private static readonly string SavedMarkup = $"<p><img src=\"?width=400&amp;height=300\" alt=\"\" data-udi=\"umb://media/{MediaKey:N}\"></p>";

        private static SlimsyService CreateServiceWithRichText() =>
            CreateService(DefaultOptions(), UmbracoContextWithMedia(MediaKey, CreateMedia()), PassThroughRichTextConverter());

        [Fact]
        public async Task ProcessMarkup_RunsBeforeTheImagesAreConverted()
        {
            var service = CreateServiceWithRichText();
            string? seen = null;

            var html = (await service.ConvertImgToResponsiveAsync(ElementWithRichText(RichTextAlias, SavedMarkup), RichTextAlias, processMarkup: markup =>
            {
                seen = markup;
                return Task.FromResult(markup.Replace("</p>", "<small class=\"credit\">Jane Smith</small></p>"));
            })).ToHtmlString();

            // The callback gets the saved markup, with data-udi still on the image
            Assert.Equal(SavedMarkup, seen);

            // Slimsy converts the image in the markup the callback returned, and data-udi is gone
            Assert.Contains("data-srcset=\"", html);
            Assert.Contains("class=\"lazyload\"", html);
            Assert.EndsWith("<small class=\"credit\">Jane Smith</small></p>", html);
            Assert.DoesNotContain("data-udi", html);
        }

        [Fact]
        public async Task ProcessMarkup_ThatChangesNothing_GivesTheSameResultAsNoCallback()
        {
            var service = CreateServiceWithRichText();
            var element = ElementWithRichText(RichTextAlias, SavedMarkup);

            var unchanged = await service.ConvertImgToResponsiveAsync(element, RichTextAlias, processMarkup: Task.FromResult);
            var none = await service.ConvertImgToResponsiveAsync(element, RichTextAlias);

            Assert.Equal(none.ToHtmlString(), unchanged.ToHtmlString());
        }

        [Fact]
        public async Task NoCallback_GivesTheSameResultAsConvertImgToResponsive()
        {
            var service = CreateServiceWithRichText();
            var element = ElementWithRichText(RichTextAlias, SavedMarkup);

            var asyncHtml = (await service.ConvertImgToResponsiveAsync(element, RichTextAlias, processMarkup: null)).ToHtmlString();
            var syncHtml = service.ConvertImgToResponsive(element, RichTextAlias).ToHtmlString();

            Assert.Equal(syncHtml, asyncHtml);
            Assert.Contains("data-srcset=\"", asyncHtml);
        }

        [Fact]
        public async Task AMissingProperty_GivesEmptyMarkup_WithoutCallingTheCallback()
        {
            var service = CreateServiceWithRichText();
            var called = false;

            var html = await service.ConvertImgToResponsiveAsync(ElementWithRichText(RichTextAlias, SavedMarkup), "otherProperty", processMarkup: markup =>
            {
                called = true;
                return Task.FromResult(markup);
            });

            Assert.Equal(string.Empty, html.ToHtmlString());
            Assert.False(called);
        }

        #endregion
    }
}
