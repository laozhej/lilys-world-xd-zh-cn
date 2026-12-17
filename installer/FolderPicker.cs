using System;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Runtime.InteropServices;

namespace LilySetup
{
    // Windows' standard folder dialog supports a typed path and the Explorer
    // navigation pane. The text fields also accept pasted and dropped paths.
    internal static class FolderPicker
    {
        [ComImport,Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")] class NativeDialog {}
        [ComImport,Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr c,ref Guid id,ref Guid iid,out IntPtr result);
            void GetParent(out IShellItem p);
            void GetDisplayName(uint name,out IntPtr s);
        }
        [ComImport,Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileDialog
        {
            [PreserveSig]int Show(IntPtr owner);
            void SetFileTypes(uint count,IntPtr spec);
            void SetFileTypeIndex(uint i);
            void GetFileTypeIndex(out uint i);
            void Advise(IntPtr events,out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint flags);
            void GetOptions(out uint flags);
            void SetDefaultFolder(IShellItem folder);
            void SetFolder(IShellItem folder);
            void GetFolder(out IShellItem folder);
            void GetCurrentSelection(out IShellItem item);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)]string name);
            void GetFileName(out IntPtr name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)]string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)]string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)]string text);
            void GetResult(out IShellItem item);
        }
        [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
        static extern void SHCreateItemFromParsingName(string path,IntPtr context,ref Guid iid,out IShellItem item);
        public static string Select(Window owner,string title,string current)
        {
            var d=(IFileDialog)new NativeDialog();IShellItem start=null,result=null;
            IntPtr text=IntPtr.Zero;
            try{
                d.GetOptions(out uint flags);
                d.SetOptions(flags|0x20|0x40|0x800|0x02000000); // folders, file system, existing path, no Recent entry
                d.SetTitle(title);d.SetOkButtonLabel("选择此文件夹");
                if(Directory.Exists(current)){
                    var id=typeof(IShellItem).GUID;
                    try{SHCreateItemFromParsingName(current,IntPtr.Zero,ref id,out start);d.SetFolder(start);}catch(COMException){}
                }
                int hr=d.Show(new WindowInteropHelper(owner).Handle);
                if(hr==unchecked((int)0x800704C7))return null;
                Marshal.ThrowExceptionForHR(hr);
                d.GetResult(out result);
                result.GetDisplayName(0x80058000,out text);
                return Marshal.PtrToStringUni(text);
            }finally{
                if(text!=IntPtr.Zero)Marshal.FreeCoTaskMem(text);
                if(result!=null)Marshal.ReleaseComObject(result);
                if(start!=null)Marshal.ReleaseComObject(start);
                Marshal.ReleaseComObject(d);
            }
        }
    }
}
