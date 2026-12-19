using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Roman {
    // A single, seekable file. The directory is ordered by level, row and column.
    sealed class Atlas : IDisposable {
        public const int Side = 512;
        const int Magic = 0x314D4F52;
        public readonly int Width, Height, Last;
        readonly int[] starts = new int[32];
        readonly long[] offsets;
        readonly int[] lengths;
        readonly FileStream file;
        public int Count { get { return offsets.Length; } }
        public int W(int z) { return (Width + (1<<z)-1)>>z; }
        public int H(int z) { return (Height + (1<<z)-1)>>z; }
        public int Columns(int z) { return (W(z)+Side-1)/Side; }
        public int Rows(int z) { return (H(z)+Side-1)/Side; }
        public int Key(int z, int x, int y) { return starts[z]+y*Columns(z)+x; }

        Atlas(FileStream stream, int width, int height) {
            file=stream; Width=width; Height=height;
            if(width<1 || height<1 || width>65535 || height>65535) throw new InvalidDataException();
            while (Math.Max(W(Last),H(Last))>2048) Last++;
            int total=0;
            for(int z=0; z<=Last; z++) {
                starts[z]=total; total+=Columns(z)*Rows(z);
            }
            offsets=new long[total]; lengths=new int[total];
        }
        public static Atlas Open(string path) {
            var stream=File.OpenRead(path);
            try {
                var r=new BinaryReader(stream);
                if(r.ReadInt32()!=Magic) throw new InvalidDataException("Invalid tile cache");
                var a=new Atlas(stream,r.ReadInt32(),r.ReadInt32());
                long size=stream.Length;
                for(int i=0;i<a.Count;i++) {
                    long p=a.offsets[i]=r.ReadInt64();
                    int n=a.lengths[i]=r.ReadInt32();
                    if(n<=0 || n>4000000 || p<12+12*a.Count || p>size-n)
                        throw new InvalidDataException("Incomplete tile cache");
                }
                return a;
            } catch { stream.Dispose(); throw; }
        }
        public BitmapSource Read(int key) {
            file.Position=offsets[key];
            byte[] data=new byte[lengths[key]];
            int n=0;
            while(n<data.Length) {
                int got=file.Read(data,n,data.Length-n);
                if(got==0) throw new EndOfStreamException();
                n+=got;
            }
            using(var ms=new MemoryStream(data,false)) {
                var frame=new JpegBitmapDecoder(ms,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad).Frames[0];
                frame.Freeze(); return frame;
            }
        }
        public void Dispose() { file.Dispose(); }

        public static void Build(string source,string path,Action<int> report) {
            string tmp=path+".partial";
            using(var input=File.OpenRead(source))
            using(var output=File.Create(tmp)) {
                var sourceFrame=new JpegBitmapDecoder(input,BitmapCreateOptions.IgnoreColorProfile |
                    BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.None).Frames[0];
                if(sourceFrame.Format!=PixelFormats.Bgr24) throw new InvalidDataException("Expected an RGB JPEG.");
                var a=new Atlas(output,sourceFrame.PixelWidth,sourceFrame.PixelHeight);
                var bands=new byte[a.Last+1][];
                for(int z=0;z<=a.Last;z++) bands[z]=new byte[Side*a.W(z)*3];
                output.Position=12+12*a.Count;
                for(int y=0;y<a.Height;y+=Side) {
                    int rows=Math.Min(Side,a.Height-y);
                    sourceFrame.CopyPixels(new Int32Rect(0,y,a.Width,rows),bands[0],3*a.Width,0);
                    a.FlushBand(bands,0,y,rows);
                    report((y+rows)*100/a.Height);
                }
                output.Position=0;
                var writer=new BinaryWriter(output);
                writer.Write(Magic); writer.Write(a.Width); writer.Write(a.Height);
                for(int i=0;i<a.Count;i++) {
                    if(a.lengths[i]==0) throw new InvalidDataException("Missing tile");
                    writer.Write(a.offsets[i]); writer.Write(a.lengths[i]);
                }
                writer.Flush();
            }
            if(File.Exists(path)) File.Replace(tmp,path,null);
            else File.Move(tmp,path);
        }
        // Keep at most 512 scanlines per scale, including during the first build.
        void FlushBand(byte[][] bands,int z,int y,int rows) {
            int w=W(z), stride=3*w;
            byte[] src=bands[z];
            for(int x=0;x<w;x+=Side) {
                int cols=Math.Min(Side,w-x), key=Key(z,x/Side,y/Side);
                byte[] buf=new byte[3*cols*rows];
                for(int r=0;r<rows;r++)
                    Buffer.BlockCopy(src,r*stride+x*3,buf,r*cols*3,cols*3);
                var tile=BitmapSource.Create(cols,rows,96,96,PixelFormats.Bgr24,null,buf,3*cols);
                var encoder=new JpegBitmapEncoder { QualityLevel=97 };
                encoder.Frames.Add(BitmapFrame.Create(tile));
                using(var ms=new MemoryStream()) {
                    encoder.Save(ms);
                    offsets[key]=file.Position;
                    lengths[key]=(int)ms.Length;
                    ms.WriteTo(file);
                }
            }
            if(z==Last) return;
            int first=(y/2)%Side;
            byte[] dst=bands[z+1];
            int dest=first*W(z+1)*3;
            for(int r=0;r<rows;r+=2) {
                int top=r*stride, bottom=Math.Min(rows-1,r+1)*stride;
                for(int c=0;c<stride;c+=6) {
                    int right=(c+3<stride)?c+3:c;
                    for(int ch=0;ch<3;ch++) {
                        dst[dest++]=(byte)((src[top+c+ch]+src[top+right+ch]+
                            src[bottom+c+ch]+src[bottom+right+ch]+2)>>2);
                    }
                }
            }
            int ready=first+(rows+1)/2;
            if(ready==Side || y+rows==H(z)) FlushBand(bands,z+1,y/2-first,ready);
        }
    }
}
