using System.Runtime.InteropServices;
partial class Studio {
 [StructLayout(LayoutKind.Sequential)] struct PropertyKey { public Guid fmt; public uint id; }
 [StructLayout(LayoutKind.Explicit,Size=24)] struct Value { [FieldOffset(0)] public ushort type; [FieldOffset(8)] public IntPtr ptr; }
 [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Props {
 void GetCount(out uint count);
 void GetAt(uint n,out PropertyKey k);
 void GetValue(ref PropertyKey k,out Value val);
 void SetValue(ref PropertyKey k,ref Value val);
 void Commit();
 }
 [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr hwnd,ref Guid iid,out Props props);
 void SetTaskbarName(){
 var iid=typeof(Props).GUID;
 if(SHGetPropertyStoreForWindow(new System.Windows.Interop.WindowInteropHelper(this).Handle,ref iid,out var store)<0)return;
 try{
 void PutText(uint id,string text){
 var k=new PropertyKey{fmt=new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),id=id};
 var v=new Value{type=31,ptr=Marshal.StringToCoTaskMemUni(text)};
 try{store.SetValue(ref k,ref v);}finally{Marshal.FreeCoTaskMem(v.ptr);}
 }
 PutText(2,"\""+Environment.ProcessPath+"\"");
 PutText(3,Environment.ProcessPath+",0");
 PutText(4,"Gesture Studio");
 PutText(5,"GestureStudio.Desktop");
 store.Commit();
 }catch(COMException ex){Debug.WriteLine(ex);}finally{Marshal.ReleaseComObject(store);}
 }
}
