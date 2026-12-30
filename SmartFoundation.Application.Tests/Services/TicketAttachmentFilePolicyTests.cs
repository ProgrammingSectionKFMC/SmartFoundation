using System.IO.Compression;
using FluentAssertions;
using SmartFoundation.Application.Services;

namespace SmartFoundation.Application.Tests.Services;

public class TicketAttachmentFilePolicyTests
{
    private static readonly byte[] Pdf = "%PDF-1.7 test"u8.ToArray();
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00];

    private static byte[] Package(params string[] entries)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var entry in entries)
                zip.CreateEntry(entry);
        }
        return buffer.ToArray();
    }

    private static string? Validate(string name, byte[] content)
    {
        using var stream = new MemoryStream(content);
        var error = TicketAttachmentFilePolicy.Validate(name, stream);
        if (error is null)
            stream.Position.Should().Be(0, "the caller copies the stream after validation");
        return error;
    }

    [Fact]
    public void Validate_AcceptsAllowedTypes()
    {
        Validate("تقرير.pdf", Pdf).Should().BeNull();
        Validate("photo.PNG", Png).Should().BeNull();
        Validate("photo.jpg", Jpg).Should().BeNull();
        Validate("photo.jpeg", Jpg).Should().BeNull();
        Validate("a.docx", Package("[Content_Types].xml", "word/document.xml")).Should().BeNull();
        Validate("a.xlsx", Package("[Content_Types].xml", "xl/workbook.xml")).Should().BeNull();
    }

    [Theory]
    [InlineData("run.exe")]
    [InlineData("page.html")]
    [InlineData("image.svg")]
    [InlineData("report.pdf.exe")]
    [InlineData("noextension")]
    [InlineData(".pdf")]
    [InlineData("")]
    public void Validate_RejectsDisallowedNames(string name) =>
        Validate(name, Pdf).Should().NotBeNull();

    [Fact]
    public void Validate_RejectsContentThatDoesNotMatchExtension()
    {
        Validate("a.pdf", "MZ executable"u8.ToArray()).Should().NotBeNull();
        Validate("a.png", Jpg).Should().NotBeNull();
        Validate("a.jpg", [0xFF]).Should().NotBeNull();
        Validate("a.docx", Pdf).Should().NotBeNull();
        Validate("a.docx", Package("[Content_Types].xml", "xl/workbook.xml")).Should().NotBeNull();
        Validate("a.xlsx", Package("payload.exe")).Should().NotBeNull();
    }

    [Fact]
    public void Validate_RejectsMacros() =>
        Validate("a.xlsx", Package("[Content_Types].xml", "xl/workbook.xml", "xl/vbaProject.bin"))
            .Should().NotBeNull();

    [Fact]
    public void Validate_EnforcesSizeLimits()
    {
        var atLimit = new byte[TicketAttachmentFilePolicy.MaxFileSizeBytes];
        Pdf.CopyTo(atLimit, 0);
        Validate("a.pdf", atLimit).Should().BeNull();

        var overLimit = new byte[TicketAttachmentFilePolicy.MaxFileSizeBytes + 1];
        Pdf.CopyTo(overLimit, 0);
        Validate("a.pdf", overLimit).Should().NotBeNull();
        Validate("a.pdf", []).Should().NotBeNull();
        Validate(new string('a', TicketAttachmentFilePolicy.MaxFileNameLength) + ".pdf", Pdf).Should().NotBeNull();
    }

    [Theory]
    [InlineData(@"C:\Users\x\تقرير.pdf", "تقرير.pdf")]
    [InlineData("../../web.config", "web.config")]
    [InlineData("a\"b\r\n.pdf", "ab.pdf")]
    [InlineData("a\u202Efdp.pdf", "afdp.pdf")]
    [InlineData(null, "")]
    public void CleanFileName_ReturnsPlainName(string? input, string expected) =>
        TicketAttachmentFilePolicy.CleanFileName(input).Should().Be(expected);
}
