
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using Qms.Api.Data;
using Qms.Api.Models;

namespace Qms.Api.Services;

public class DCRPdfService
{
    private readonly QmsDbContext _context;
    private readonly IWebHostEnvironment _environment;

    private const bool ShowPlaceholders = true;

    private const double Left = 28;
    private const double TableWidth = 539;
    private const double TableTop = 68;
    private const double PageBottom = 814;
    private const double LineHeight = 11;

    private const double LabelW = 102.4;
    private const double ValueW = 167.1;

    static DCRPdfService()
    {
        GlobalFontSettings.UseWindowsFontsUnderWindows = true;
    }

    public DCRPdfService(
        QmsDbContext context,
        IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    // ==========================================
    // PDF GENERATION AND AUTHORIZATION
    // ==========================================

    public async Task<byte[]> GeneratePdfAsync(int dcrRequestId, int userId)
    {
        var dcr = await _context.DCRRequests
            .AsNoTracking()
            .Include(d => d.Department)
            .Include(d => d.DocumentType)
            .FirstOrDefaultAsync(d => d.Id == dcrRequestId);

        if (dcr == null)
            throw new KeyNotFoundException("DCR request not found.");

        bool isCreator = dcr.CreatedByUserId == userId;

        int workflowId = await _context.WorkFlowInstances
            .Where(w => w.DCRRequestId == dcrRequestId)
            .Select(w => w.Id)
            .FirstOrDefaultAsync();

        bool isAssignedApprover = workflowId > 0 &&
            await _context.WorkflowStages.AnyAsync(s =>
                s.WorkflowInstanceId == workflowId &&
                s.ApproverId == userId);

        if (!isCreator && !isAssignedApprover)
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to download this DCR PDF.");
        }

        return CreatePdf(dcr);
    }

    // ==========================================
    // LOGO PATH
    // ==========================================

    private string GetLogoPath()
    {
        string relativePath = Path.GetFullPath(
            Path.Combine(
                _environment.ContentRootPath,
                "..",
                "..",
                "frontend",
                "public",
                "assets",
                "fujitec-logo.png"));

        if (File.Exists(relativePath))
            return relativePath;

        const string fallbackPath =
            @"D:\Prasad-Intern\QMS\src\frontend\public\assets\fujitec-logo.png";

        return fallbackPath;
    }

    // ==========================================
    // DOCUMENT LAYOUT
    // ==========================================

    private byte[] CreatePdf(DCRRequest dcr)
    {
        using var document = new PdfDocument();

        var state = new State(document, GetLogoPath());

        NewPage(state);

        RecipientRow(state);

        PairRow(
            state,
            new Field(
                "DCR Reference Number",
                dcr.ReferenceNumber,
                "Generated after submission"),
            new Field(
                "Date of Request",
                FormatDate(dcr.RequestDate),
                "dd-mm-yyyy",
                Required: true));

        PairRow(
            state,
            new Field(
                "Department",
                dcr.Department?.DepartmentName,
                "",
                Required: true),
            new Field(
                "Standard",
                dcr.Standard,
                "Select Standard",
                Required: true));

        PairRow(
            state,
            new Field(
                "DCR Purpose",
                dcr.RequestType,
                "Select Purpose",
                Required: true),
            new Field(
                "Document Type",
                dcr.DocumentType?.TypeName,
                "Select Document Type",
                Required: true));

        if (dcr.RequestType == "Revision" ||
            dcr.RequestType == "Obsolete")
        {
            string selected =
                $"{dcr.DocumentNo} - {dcr.DocumentTitle} " +
                $"(Rev: {FormatRevision(dcr.CurrentRevisionNumber)})";

            WideRow(
                state,
                new Field(
                    "Select Existing Document",
                    selected,
                    "",
                    Required: true),
                31);
        }

        WideRow(
            state,
            new Field(
                "Document Title",
                dcr.DocumentTitle,
                "Enter document title",
                Required: true),
            31);

        PairRow(
            state,
            new Field(
                "Document No",
                dcr.DocumentNo,
                "Document number"),
            new Field(
                "Current Revision",
                FormatRevision(dcr.CurrentRevisionNumber),
                "Automatically populated from Master List"));

        PairRow(
            state,
            new Field(
                "Effective Date of Implementation",
                FormatDate(dcr.EffectiveDateofImplementation),
                "dd-mm-yyyy"),
            new Field(
                "New Revision Number",
                FormatRevision(dcr.NewRevisionNumber),
                ""));

        PairRow(
            state,
            new Field(
                "Process Owner",
                dcr.ProcessOwnerName,
                ""),
            new Field(
                "Approval Date",
                FormatDate(dcr.ApprovalDate),
                "dd-mm-yyyy"));

        Section(
            state,
            "Description Before Changes",
            dcr.DescriptionBeforechange,
            "Describe the existing document or current condition");

        Section(
            state,
            "Description After Changes",
            dcr.DescriptionAfterchange,
            "Describe the proposed changes");

        TextAreaRow(
            state,
            "Reason for Changes",
            dcr.Reasonforchange,
            "Explain why this change is required",
            58,
            false);

        AttachmentRow(state, dcr.AttachmentPath);

        string status = dcr.Status?.Trim() ?? "";

        bool accepted = status.Equals(
            "Approved",
            StringComparison.OrdinalIgnoreCase);

        bool rejected = status.Equals(
            "Rejected",
            StringComparison.OrdinalIgnoreCase);

        DecisionRow(state, accepted, rejected);

        TextAreaRow(
            state,
            "If Rejected (Reason)",
            rejected ? dcr.RejectionReason : null,
            "To be completed by the approver",
            50,
            true);

        FooterRow(state);

        foreach (var graphics in state.Pages)
        {
            graphics.Dispose();
        }

        using var stream = new MemoryStream();

        document.Save(stream);

        return stream.ToArray();
    }

    // ==========================================
    // PAGE HEADER
    // ==========================================

    private static void NewPage(State state)
    {
        var pdfPage = state.Document.AddPage();

        pdfPage.Size = PageSize.A4;

        var graphics = XGraphics.FromPdfPage(pdfPage);

        state.Pages.Add(graphics);
        state.G = graphics;
        state.Y = TableTop;

        double pageWidth = pdfPage.Width.Point;

        if (File.Exists(state.LogoPath))
        {
            using var logo = XImage.FromFile(state.LogoPath);

            double scale = Math.Min(
                105.0 / logo.PixelWidth,
                43.0 / logo.PixelHeight);

            double width = logo.PixelWidth * scale;
            double height = logo.PixelHeight * scale;

            graphics.DrawImage(
                logo,
                Left + 8,
                20 + (43 - height) / 2,
                width,
                height);
        }

        graphics.DrawString(
            "DOCUMENT CHANGE REQUEST",
            Font(14, true),
            new XSolidBrush(XColor.FromArgb(32, 41, 56)),
            new XRect(0, 30, pageWidth, 25),
            XStringFormats.Center);

        graphics.DrawLine(
            BorderPen(),
            Left,
            63,
            Left + TableWidth,
            63);
    }

    // ==========================================
    // RECIPIENT ROW
    // ==========================================

    private static void RecipientRow(State state)
    {
        const double height = 24;

        EnsureSpace(state, height);

        Cell(state, Left, TableWidth, height, false);

        Text(
            state,
            "To:",
            Font(8.5, true),
            XBrushes.Black,
            Left + 7,
            state.Y + 7);

        Text(
            state,
            "Quality Manager,",
            Font(8.5),
            XBrushes.Black,
            Left + 28,
            state.Y + 7);

        state.Y += height;
    }

    // ==========================================
    // FOOTER ROW
    // ==========================================

    private static void FooterRow(State state)
    {
        const double height = 25;

        EnsureSpace(state, height);

        Cell(state, Left, TableWidth, height, false);

        var font = new XFont("Times New Roman", 9);

        var brush = new XSolidBrush(
            XColor.FromArgb(102, 102, 102));

        var rect = new XRect(
            Left + 10,
            state.Y,
            TableWidth - 20,
            height);

        Text(
            state,
            "Issue No.: 02",
            font,
            brush,
            Left + 12,
            state.Y + 8);

        state.G.DrawString(
            $"Page {state.Pages.Count} of {state.Pages.Count}",
            font,
            brush,
            rect,
            XStringFormats.Center);

        state.G.DrawString(
            "QAD-F",
            font,
            brush,
            rect,
            XStringFormats.CenterRight);

        state.Y += height;
    }

    // ==========================================
    // PAIR ROW
    // ==========================================

    private static void PairRow(
        State state,
        Field first,
        Field second)
    {
        var firstLines = Wrap(
            state.G,
            first.Value,
            Font(8.5),
            InputTextWidth(ValueW));

        var secondLines = Wrap(
            state.G,
            second.Value,
            Font(8.5),
            InputTextWidth(ValueW));

        int maxLines = Math.Max(
            1,
            Math.Max(firstLines.Count, secondLines.Count));

        double height = Math.Max(
            31,
            maxLines * LineHeight + 20);

        EnsureSpace(state, height);

        double x = Left;

        foreach (var item in new[]
        {
            (Field: first, Lines: firstLines),
            (Field: second, Lines: secondLines)
        })
        {
            Label(
                state,
                x,
                LabelW,
                height,
                item.Field.Label,
                item.Field.Required);

            x += LabelW;

            Cell(
                state,
                x,
                ValueW,
                height,
                false);

            Input(
                state,
                x + 6,
                state.Y + 5,
                ValueW - 12,
                height - 10,
                item.Field,
                item.Lines);

            x += ValueW;
        }

        state.Y += height;
    }

    // ==========================================
    // FULL-WIDTH VALUE ROW
    // ==========================================

    private static void WideRow(
        State state,
        Field field,
        double minHeight)
    {
        double width = TableWidth - LabelW;

        var lines = Wrap(
            state.G,
            field.Value,
            Font(8.5),
            InputTextWidth(width));

        double height = Math.Max(
            minHeight,
            lines.Count * LineHeight + 20);

        EnsureSpace(state, height);

        Label(
            state,
            Left,
            LabelW,
            height,
            field.Label,
            field.Required);

        Cell(
            state,
            Left + LabelW,
            width,
            height,
            false);

        Input(
            state,
            Left + LabelW + 6,
            state.Y + 5,
            width - 12,
            height - 10,
            field,
            lines);

        state.Y += height;
    }

    // ==========================================
    // DESCRIPTION SECTIONS
    // ==========================================

    private static void Section(
        State state,
        string heading,
        string? value,
        string placeholder)
    {
        EnsureSpace(state, 83);

        SectionHeading(state, heading);

        Box(
            state,
            Left,
            TableWidth,
            value,
            placeholder,
            63,
            false,
            onNewPage: () =>
                SectionHeading(state, heading + " (Continued)"));
    }

    private static void SectionHeading(
        State state,
        string heading)
    {
        state.G.DrawRectangle(
            BorderPen(),
            new XSolidBrush(
                XColor.FromArgb(238, 241, 245)),
            Left,
            state.Y,
            TableWidth,
            20);

        Text(
            state,
            heading.ToUpperInvariant(),
            Font(8, true),
            XBrushes.Black,
            Left + 7,
            state.Y + 5);

        state.Y += 20;
    }

    // ==========================================
    // TEXTAREA ROW
    // ==========================================

    private static void TextAreaRow(
        State state,
        string label,
        string? value,
        string placeholder,
        double minHeight,
        bool readOnly)
    {
        EnsureSpace(state, minHeight);

        Box(
            state,
            Left + LabelW,
            TableWidth - LabelW,
            value,
            placeholder,
            minHeight,
            readOnly,
            label: label);
    }

    // ==========================================
    // TEXTAREA BOX
    // ==========================================

    private static void Box(
        State state,
        double x,
        double width,
        string? value,
        string placeholder,
        double minHeight,
        bool readOnly,
        string? label = null,
        Action? onNewPage = null)
    {
        bool empty = string.IsNullOrWhiteSpace(value);

        string shown = empty
            ? (ShowPlaceholders ? placeholder : "")
            : value!.Trim();

        var lines = Wrap(
            state.G,
            shown,
            Font(8.5),
            width - 28);

        int index = 0;
        bool firstSegment = true;

        do
        {
            double available = ContentBottom - state.Y;

            if (available < minHeight)
            {
                Break(state);
                onNewPage?.Invoke();

                available = ContentBottom - state.Y;
            }

            int count;

            if (lines.Count == 0)
            {
                count = 0;
            }
            else
            {
                int fit = Math.Max(
                    1,
                    (int)Math.Floor(
                        (available - 14) / LineHeight));

                count = Math.Min(
                    fit,
                    lines.Count - index);
            }

            double height = Math.Max(
                minHeight,
                count * LineHeight + 14);

            if (height > available)
            {
                if (state.Y > TableTop + 0.1)
                {
                    Break(state);
                    onNewPage?.Invoke();
                    continue;
                }

                height = available;
            }

            if (label != null)
            {
                Label(
                    state,
                    Left,
                    LabelW,
                    height,
                    label,
                    false);
            }

            Cell(
                state,
                x,
                width,
                height,
                false);

            InputBox(
                state,
                x + 6,
                state.Y + 6,
                width - 12,
                height - 12,
                readOnly);

            ResizeGrip(
                state,
                x + width - 8,
                state.Y + height - 8);

            for (int i = 0; i < count; i++)
            {
                Text(
                    state,
                    lines[index + i],
                    Font(8.5),
                    empty ? Grey() : ValueBrush(),
                    x + 13,
                    state.Y + 11 + i * LineHeight);
            }

            index += count;
            state.Y += height;

            firstSegment = false;

            if (index < lines.Count)
            {
                Break(state);
                onNewPage?.Invoke();
            }
        }
        while (index < lines.Count || firstSegment);
    }

    // ==========================================
    // ATTACHMENT ROW
    // ==========================================

    private static void AttachmentRow(
        State state,
        string? path)
    {
        string name = string.IsNullOrWhiteSpace(path)
            ? "No file chosen"
            : Path.GetFileName(path);

        double width = TableWidth - LabelW;

        var lines = Wrap(
            state.G,
            name,
            Font(8),
            width - 80);

        double height = Math.Max(
            33,
            lines.Count * LineHeight + 22);

        EnsureSpace(state, height);

        Label(
            state,
            Left,
            LabelW,
            height,
            "Word / Excel File Attachment",
            false);

        Cell(
            state,
            Left + LabelW,
            width,
            height,
            false);

        double x = Left + LabelW + 6;

        state.G.DrawRoundedRectangle(
            new XPen(XColor.FromArgb(118, 118, 118), 0.6),
            new XSolidBrush(XColor.FromArgb(239, 239, 239)),
            x,
            state.Y + 5,
            58,
            13,
            3,
            3);

        state.G.DrawString(
            "Choose File",
            Font(7.5),
            XBrushes.Black,
            new XRect(x, state.Y + 5, 58, 13),
            XStringFormats.Center);

        for (int i = 0; i < lines.Count; i++)
        {
            Text(
                state,
                lines[i],
                Font(8),
                ValueBrush(),
                x + 63,
                state.Y + 7 + i * LineHeight);
        }

        Text(
            state,
            "Allowed formats: DOC, DOCX, XLS and XLSX. " +
            "Maximum file size: 50 MB. PDF files are not accepted.",
            Font(6.5),
            Grey(),
            x,
            state.Y + height - 11);

        state.Y += height;
    }

    // ==========================================
    // APPROVAL DECISION ROW
    // ==========================================

    private static void DecisionRow(
        State state,
        bool accepted,
        bool rejected)
    {
        const double height = 30;

        EnsureSpace(state, height);

        Label(
            state,
            Left,
            LabelW,
            height,
            "Decision of Approval Authority",
            false);

        Radio(
            state,
            Left + LabelW,
            ValueW,
            height,
            "Accepted",
            accepted);

        Radio(
            state,
            Left + LabelW + ValueW,
            LabelW + ValueW,
            height,
            "Rejected",
            rejected);

        state.Y += height;
    }

    private static void Radio(
        State state,
        double x,
        double width,
        double height,
        string label,
        bool selected)
    {
        Cell(
            state,
            x,
            width,
            height,
            false);

        double top = state.Y + height / 2 - 4;

        var color = selected
            ? XColor.FromArgb(38, 52, 69)
            : XColor.FromArgb(200, 200, 200);

        state.G.DrawEllipse(
            new XPen(color, 0.9),
            XBrushes.White,
            x + 9,
            top,
            8,
            8);

        if (selected)
        {
            state.G.DrawEllipse(
                new XSolidBrush(color),
                x + 11,
                top + 2,
                4,
                4);
        }

        Text(
            state,
            label,
            Font(8.5),
            ValueBrush(),
            x + 22,
            top - 1);
    }

    // ==========================================
    // LABEL
    // ==========================================

    private static void Label(
        State state,
        double x,
        double width,
        double height,
        string label,
        bool required)
    {
        Cell(
            state,
            x,
            width,
            height,
            true);

        var font = Font(8, true);

        var lines = Wrap(
            state.G,
            label,
            font,
            width - 18);

        double y = state.Y +
            (height - lines.Count * LineHeight) / 2 + 1;

        foreach (string line in lines)
        {
            Text(
                state,
                line,
                font,
                XBrushes.Black,
                x + 7,
                y);

            y += LineHeight;
        }

        if (required && lines.Count > 0)
        {
            double starX = x + 9 +
                state.G.MeasureString(lines[^1], font).Width;

            Text(
                state,
                "*",
                font,
                XBrushes.Black,
                starX,
                y - LineHeight);
        }
    }

    // ==========================================
    // INPUT FIELD
    // ==========================================

    private static void Input(
        State state,
        double x,
        double y,
        double width,
        double height,
        Field field,
        List<string> lines)
    {
        InputBox(
            state,
            x,
            y,
            width,
            height,
            false);

        bool empty = string.IsNullOrWhiteSpace(field.Value);

        if (empty)
        {
            lines = Wrap(
                state.G,
                ShowPlaceholders ? field.Placeholder : "",
                Font(7.5),
                width - 12);
        }

        double textY = y +
            (height - lines.Count * LineHeight) / 2 + 1;

        foreach (string line in lines)
        {
            Text(
                state,
                line,
                Font(empty ? 7.5 : 8.5),
                empty ? Grey() : ValueBrush(),
                x + 6,
                textY);

            textY += LineHeight;
        }

        // Dropdown arrows have been removed.
        // Values are displayed as plain text.
    }

    private static double InputTextWidth(double cellWidth)
    {
        return cellWidth - 24;
    }

    // ==========================================
    // INPUT BOX
    // ==========================================

    private static void InputBox(
        State state,
        double x,
        double y,
        double width,
        double height,
        bool readOnly)
    {
        XBrush fill = readOnly
            ? new XSolidBrush(XColor.FromArgb(240, 242, 245))
            : XBrushes.White;

        state.G.DrawRoundedRectangle(
            new XPen(XColor.FromArgb(203, 210, 220), 0.7),
            fill,
            x,
            y,
            width,
            height,
            4,
            4);
    }

    private static void ResizeGrip(
        State state,
        double right,
        double bottom)
    {
        var pen = new XPen(
            XColor.FromArgb(110, 110, 110),
            0.6);

        state.G.DrawLine(
            pen,
            right - 7,
            bottom,
            right,
            bottom - 7);

        state.G.DrawLine(
            pen,
            right - 3.5,
            bottom,
            right,
            bottom - 3.5);
    }

    // ==========================================
    // TABLE CELL
    // ==========================================

    private static void Cell(
        State state,
        double x,
        double width,
        double height,
        bool isLabel)
    {
        XBrush fill = isLabel
            ? new XSolidBrush(
                XColor.FromArgb(248, 249, 251))
            : XBrushes.White;

        state.G.DrawRectangle(
            BorderPen(),
            fill,
            x,
            state.Y,
            width,
            height);
    }

    // ==========================================
    // DRAWING HELPERS
    // ==========================================

    private static void Text(
        State state,
        string text,
        XFont font,
        XBrush brush,
        double x,
        double y)
    {
        state.G.DrawString(
            text,
            font,
            brush,
            x,
            y,
            XStringFormats.TopLeft);
    }

    private static XFont Font(
        double size,
        bool bold = false)
    {
        return new XFont(
            "Arial",
            size,
            bold
                ? XFontStyleEx.Bold
                : XFontStyleEx.Regular);
    }

    private static XPen BorderPen()
    {
        return new XPen(
            XColor.FromArgb(69, 69, 69),
            0.7);
    }

    private static XBrush Grey()
    {
        return new XSolidBrush(
            XColor.FromArgb(125, 135, 150));
    }

    private static XBrush ValueBrush()
    {
        return new XSolidBrush(
            XColor.FromArgb(38, 52, 69));
    }

    // ==========================================
    // PAGE SPACE
    // ==========================================

    private const double ContentBottom = PageBottom;

    private static void Break(State state)
    {
        NewPage(state);
    }

    private static void EnsureSpace(
        State state,
        double height)
    {
        if (state.Y + height > ContentBottom)
        {
            Break(state);
        }
    }

    // ==========================================
    // TEXT WRAPPING
    // ==========================================

    private static List<string> Wrap(
        XGraphics graphics,
        string? text,
        XFont font,
        double maxWidth)
    {
        var result = new List<string>();

        if (string.IsNullOrWhiteSpace(text))
            return result;

        string normalized = text
            .Trim()
            .Replace("\r\n", "\n")
            .Replace('\r', '\n');

        foreach (string paragraph in normalized.Split('\n'))
        {
            string line = "";

            foreach (string word in paragraph.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries))
            {
                string candidate = line.Length == 0
                    ? word
                    : line + " " + word;

                if (graphics.MeasureString(
                    candidate,
                    font).Width <= maxWidth)
                {
                    line = candidate;
                    continue;
                }

                if (line.Length > 0)
                {
                    result.Add(line);
                }

                line = "";

                foreach (char c in word)
                {
                    if (line.Length > 0 &&
                        graphics.MeasureString(
                            line + c,
                            font).Width > maxWidth)
                    {
                        result.Add(line);
                        line = "";
                    }

                    line += c;
                }
            }

            result.Add(line);
        }

        return result;
    }

    // ==========================================
    // FORMAT HELPERS
    // ==========================================

    private static string FormatDate(DateOnly? date)
    {
        return date.HasValue
            ? FormatDate(date.Value)
            : "";
    }

    private static string FormatDate(DateOnly date)
    {
        return date.ToString(
            "dd-MM-yyyy",
            CultureInfo.InvariantCulture);
    }

    private static string FormatRevision(int? revision)
    {
        return revision?.ToString("D3") ?? "";
    }

    // ==========================================
    // INTERNAL TYPES
    // ==========================================

    private sealed record Field(
        string Label,
        string? Value,
        string Placeholder,
        bool Required = false);

    private sealed class State
    {
        public State(
            PdfDocument document,
            string logoPath)
        {
            Document = document;
            LogoPath = logoPath;
        }

        public PdfDocument Document { get; }

        public string LogoPath { get; }

        public XGraphics G { get; set; } = null!;

        public double Y { get; set; }

        public List<XGraphics> Pages { get; } = new();
    }
}
