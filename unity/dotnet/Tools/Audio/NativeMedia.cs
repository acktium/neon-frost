using System;
using System.Runtime.InteropServices;

namespace NeonFrost.Tools.Audio
{
    /// <summary>Verweist auf die Funktionen von Windows zum Lesen von Musikdateien.</summary>
    internal static class NativeMedia
    {
        [DllImport("mfplat.dll", ExactSpelling = true)]
        public static extern int MFStartup(int version, int flags);

        [DllImport("mfplat.dll", ExactSpelling = true)]
        public static extern int MFShutdown();

        [DllImport("mfplat.dll", ExactSpelling = true)]
        public static extern int MFCreateMediaType(out IMediaType type);

        [DllImport("mfreadwrite.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        public static extern int MFCreateSourceReaderFromURL(string url, IntPtr attributes, out IMediaReader reader);
    }

    // Die folgenden Schnittstellen gehören Windows. Es zählt allein die Reihenfolge der Methoden; ungenutzte Plätze heißen SlotN.

    /// <summary>IMFMediaType.</summary>
    [ComImport]
    [Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMediaType
    {
        void Slot0();
        void Slot1();
        void Slot2();
        void Slot3();

        [PreserveSig]
        int GetUINT32(ref Guid key, out int value);

        void Slot5();
        void Slot6();
        void Slot7();
        void Slot8();
        void Slot9();
        void Slot10();
        void Slot11();
        void Slot12();
        void Slot13();
        void Slot14();
        void Slot15();
        void Slot16();
        void Slot17();
        void Slot18();
        void Slot19();
        void Slot20();

        [PreserveSig]
        int SetGUID(ref Guid key, ref Guid value);
    }

    /// <summary>IMFSourceReader.</summary>
    [ComImport]
    [Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMediaReader
    {
        void Slot0();
        void Slot1();
        void Slot2();

        [PreserveSig]
        int GetCurrentMediaType(uint stream, out IMediaType type);

        [PreserveSig]
        int SetCurrentMediaType(uint stream, IntPtr reserved, IMediaType type);

        void Slot5();

        [PreserveSig]
        int ReadSample(uint stream, uint control, out uint actualStream, out uint flags, out long time, out IMediaSample sample);
    }

    /// <summary>IMFSample.</summary>
    [ComImport]
    [Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMediaSample
    {
        void Slot0();
        void Slot1();
        void Slot2();
        void Slot3();
        void Slot4();
        void Slot5();
        void Slot6();
        void Slot7();
        void Slot8();
        void Slot9();
        void Slot10();
        void Slot11();
        void Slot12();
        void Slot13();
        void Slot14();
        void Slot15();
        void Slot16();
        void Slot17();
        void Slot18();
        void Slot19();
        void Slot20();
        void Slot21();
        void Slot22();
        void Slot23();
        void Slot24();
        void Slot25();
        void Slot26();
        void Slot27();
        void Slot28();
        void Slot29();
        void Slot30();
        void Slot31();
        void Slot32();
        void Slot33();
        void Slot34();
        void Slot35();
        void Slot36();
        void Slot37();

        [PreserveSig]
        int ConvertToContiguousBuffer(out IMediaBuffer buffer);
    }

    /// <summary>IMFMediaBuffer.</summary>
    [ComImport]
    [Guid("045fa593-8799-42b8-bc8d-8968c6453507")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMediaBuffer
    {
        [PreserveSig]
        int Lock(out IntPtr data, out int maxLength, out int length);

        [PreserveSig]
        int Unlock();
    }
}
