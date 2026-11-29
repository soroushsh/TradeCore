using System.Collections;
using System.Data.Common;
using System.Reflection;
using System.Text;
using TradeCore.Infrastructure.Persistence.ExactNumerics;

namespace TradeCore.ProviderTests;

// TEST ONLY: observe the actual wrapper boundary without replacing its decisions.
// Can delegate to a real Npgsql reader or expose independently supplied wire bytes.
public sealed class ExactTextObservationReader : DbDataReader
{
    private readonly DbDataReader? native;
    private readonly byte[] data;
    private readonly long length;
    public string TypeName { get; set; } = "text";
    public int MetadataCalls { get; private set; }
    public int LengthCalls { get; private set; }
    public int CharacterScans { get; private set; }
    public int StringDecodes { get; private set; }
    public int StreamOpens { get; private set; }
    public long BytesRead { get; private set; }
    // Optional TEST-ONLY composition gates. Invoked only by the reader-owning worker;
    // controllers may signal/wait but must not touch the underlying native reader.
    public Action? AfterLengthRead { get; init; }
    public Action? BeforeStreamOpen { get; init; }
    public ExactTextObservationReader(byte[] data,long? metadataLength=null)
    { this.data=data;length=metadataLength??data.LongLength; }
    public ExactTextObservationReader(DbDataReader native)
    { this.native=native;data=[]; }
    public static DbDataReader Guard(DbDataReader inner,ExactNumericPolicy policy)
        => (DbDataReader)Activator.CreateInstance(typeof(ExactNumericPolicy).Assembly.GetType(
            "TradeCore.Infrastructure.Persistence.ExactNumerics.ExactProviderDataReader",true)!,
            BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,[inner,policy],null)!;
    public override string GetDataTypeName(int ordinal)
    { MetadataCalls++;return native?.GetDataTypeName(ordinal)??TypeName; }
    public override long GetBytes(int ordinal,long offset,byte[]? buffer,int start,int count)
    {
        LengthCalls++;
        if(native is not null)
        {
            var result=native.GetBytes(ordinal,offset,buffer,start,count);
            AfterLengthRead?.Invoke();return result;
        }
        if(buffer is not null)throw new NotSupportedException();
        return length;
    }
    public override long GetChars(int ordinal,long offset,char[]? buffer,int start,int count)
    { CharacterScans++;return native?.GetChars(ordinal,offset,buffer,start,count)??Encoding.UTF8.GetCharCount(data); }
    public override string GetString(int ordinal)
    { StringDecodes++;return native?.GetString(ordinal)??Encoding.UTF8.GetString(data); }
    public override T GetFieldValue<T>(int ordinal)
    {
        if(typeof(T)!=typeof(Stream))throw new NotSupportedException();
        BeforeStreamOpen?.Invoke();
        StreamOpens++;
        return (T)(object)new ObservedStream(native?.GetFieldValue<Stream>(ordinal)??new MemoryStream(data),this);
    }
    private sealed class ObservedStream(Stream stream,ExactTextObservationReader owner):Stream
    {
        public override int Read(Span<byte> buffer){var n=stream.Read(buffer);owner.BytesRead+=n;return n;}
        public override int Read(byte[] buffer,int offset,int count)=>Read(buffer.AsSpan(offset,count));
        public override int ReadByte(){var n=stream.ReadByte();if(n>=0)owner.BytesRead++;return n;}
        public override bool CanRead=>stream.CanRead;public override bool CanSeek=>false;public override bool CanWrite=>false;
        public override long Length=>throw new NotSupportedException();public override long Position{get=>throw new NotSupportedException();set=>throw new NotSupportedException();}
        public override void Flush()=>throw new NotSupportedException();public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException();
        public override void SetLength(long value)=>throw new NotSupportedException();public override void Write(byte[] buffer,int offset,int count)=>throw new NotSupportedException();
        protected override void Dispose(bool disposing){if(disposing)stream.Dispose();base.Dispose(disposing);}
    }
    public override bool Read()=>native?.Read()??true;public override bool NextResult()=>native?.NextResult()??false;
    public override bool IsDBNull(int i)=>native?.IsDBNull(i)??false;
    public override int Depth=>native?.Depth??0;public override int FieldCount=>native?.FieldCount??1;
    public override bool HasRows=>native?.HasRows??true;public override bool IsClosed=>native?.IsClosed??false;
    public override int RecordsAffected=>native?.RecordsAffected??0;
    public override string GetName(int i)=>native?.GetName(i)??"Value";public override int GetOrdinal(string name)=>native?.GetOrdinal(name)??0;
    public override Type GetFieldType(int i)=>native?.GetFieldType(i)??typeof(string);
    public override object GetValue(int i)=>throw new NotSupportedException();public override int GetValues(object[] values)=>throw new NotSupportedException();
    public override object this[int i]=>throw new NotSupportedException();public override object this[string name]=>throw new NotSupportedException();
    public override bool GetBoolean(int i)=>throw new NotSupportedException();public override byte GetByte(int i)=>throw new NotSupportedException();
    public override char GetChar(int i)=>throw new NotSupportedException();public override DateTime GetDateTime(int i)=>throw new NotSupportedException();
    public override decimal GetDecimal(int i)=>throw new NotSupportedException();public override double GetDouble(int i)=>throw new NotSupportedException();
    public override float GetFloat(int i)=>throw new NotSupportedException();public override Guid GetGuid(int i)=>throw new NotSupportedException();
    public override short GetInt16(int i)=>throw new NotSupportedException();public override int GetInt32(int i)=>throw new NotSupportedException();
    public override long GetInt64(int i)=>throw new NotSupportedException();public override IEnumerator GetEnumerator()=>throw new NotSupportedException();
}
