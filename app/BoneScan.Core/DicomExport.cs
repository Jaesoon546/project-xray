using System.Globalization;
using System.Runtime.InteropServices;
using FellowOakDicom;
using FellowOakDicom.Imaging;
using FellowOakDicom.IO.Buffer;

namespace BoneScan.Core;

/// 저에너지 영상을 DICOM(Secondary Capture) 파일로 저장합니다. 환자 정보 대신 스캔 번호만 넣습니다.
public static class DicomExport
{
    public static void Save(string path, ScanFrame f, Analysis a, DateTime measuredAt)
    {
        string spacing = f.PixelMm.ToString("0.####", CultureInfo.InvariantCulture);
        var ds = new DicomDataset(DicomTransferSyntax.ExplicitVRLittleEndian)
        {
            { DicomTag.SOPClassUID, DicomUID.SecondaryCaptureImageStorage },
            { DicomTag.SOPInstanceUID, DicomUID.Generate() },
            { DicomTag.StudyInstanceUID, DicomUID.Generate() },
            { DicomTag.SeriesInstanceUID, DicomUID.Generate() },
            { DicomTag.PatientID, f.Name },
            { DicomTag.PatientName, "TEST^SAMPLE" },
            { DicomTag.PatientBirthDate, "" },
            { DicomTag.PatientSex, "" },
            { DicomTag.StudyDate, measuredAt },
            { DicomTag.StudyTime, measuredAt },
            { DicomTag.AccessionNumber, "" },
            { DicomTag.ReferringPhysicianName, "" },
            { DicomTag.StudyID, "1" },
            { DicomTag.SeriesNumber, "1" },
            { DicomTag.InstanceNumber, "1" },
            { DicomTag.Modality, "OT" },
            { DicomTag.ConversionType, "WSD" },
            { DicomTag.ImageComments, FormattableString.Invariant($"Research only. peak={a.PeakScore:F2} row={a.Row} col={a.Col} threshold={a.Threshold:F2}") },
            { DicomTag.SamplesPerPixel, (ushort)1 },
            { DicomTag.PhotometricInterpretation, PhotometricInterpretation.Monochrome2.Value },
            { DicomTag.Rows, (ushort)f.Rows },
            { DicomTag.Columns, (ushort)f.Cols },
            { DicomTag.PixelSpacing, spacing, spacing },
            { DicomTag.BitsAllocated, (ushort)16 },
            { DicomTag.BitsStored, (ushort)16 },
            { DicomTag.HighBit, (ushort)15 },
            { DicomTag.PixelRepresentation, (ushort)1 },  // 부호 있는 정수
            { DicomTag.RescaleIntercept, "0" },
            { DicomTag.RescaleSlope, "0.0001" },
            { DicomTag.RescaleType, "US" },
            { DicomTag.WindowCenter, "0.5" },
            { DicomTag.WindowWidth, "1.2" },
        };
        DicomPixelData.Create(ds, true).AddFrame(new MemoryByteBuffer(MemoryMarshal.AsBytes<short>(f.Low).ToArray()));
        new DicomFile(ds).Save(path);
    }
}
