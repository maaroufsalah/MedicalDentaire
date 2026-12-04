using FluentAssertions;
using MedicalDentaire.Application.Files;
using MedicalDentaire.Domain.Settings;

namespace MedicalDentaire.UnitTests;

public sealed class FileRulesTests
{
    [Fact]
    public void Jpeg_metadata_is_removed_and_the_image_data_kept()
    {
        byte[] exif = [0xFF, 0xE1, 0x00, 0x0A, (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0, 0x47, 0x50];
        byte[] jfif = [0xFF, 0xE0, 0x00, 0x04, 0x4A, 0x46];
        byte[] comment = [0xFF, 0xFE, 0x00, 0x05, (byte)'G', (byte)'P', (byte)'S'];
        byte[] scan = [0xFF, 0xDA, 0x00, 0x02, 0x11, 0x22, 0xFF, 0xD9];
        byte[] jpeg = [0xFF, 0xD8, .. jfif, .. exif, .. comment, .. scan];

        FileKinds.Detect(jpeg).Should().Be(FileKind.Jpeg);
        MetadataStripper.Strip(FileKind.Jpeg, jpeg).Should().Equal([0xFF, 0xD8, .. jfif, .. scan]);
    }

    [Fact]
    public void Svg_html_and_executables_are_never_recognised()
    {
        FileKinds.Detect("<svg xmlns=\"http://www.w3.org/2000/svg\"/>"u8).Should().BeNull();
        FileKinds.Detect("<html><script>x</script></html>"u8).Should().BeNull();
        FileKinds.Detect([0x4D, 0x5A, 0x90, 0x00]).Should().BeNull();
        FileKinds.Detect("%PDF-1.7"u8).Should().Be(FileKind.Pdf);
    }

    [Fact]
    public void Keys_are_built_by_the_platform_inside_the_tenant_folder()
    {
        var tenant = Guid.NewGuid();
        var product = Guid.NewGuid();
        FileKeys.For(tenant, FileCategory.ProductImage, FileKind.Webp, "Product", product, new DateTime(2026, 12, 4))
            .Should().MatchRegex($@"^tenants/{tenant:D}/products/{product:D}/images/[0-9a-f]{{32}}\.webp$");
        FileKeys.For(tenant, FileCategory.Import, FileKind.Xlsx, null, null, new DateTime(2026, 12, 4)).Should().StartWith($"tenants/{tenant:D}/imports/2026-12/");
        FileKeys.For(tenant, FileCategory.Attachment, FileKind.Png, "../../x", Guid.Empty, DateTime.UtcNow).Should().NotContain("..");
        FileKeys.Document(tenant, "Invoice", new DateOnly(2026, 12, 4), "FA-2026/00012", "ar").Should().Be($"tenants/{tenant:D}/documents/invoice/2026/FA-2026_00012.ar.pdf");
    }
}
