using System.Numerics;

namespace TradeCore.ProviderTests;

// Expected quotients are computed with the CLR BigInteger implementation in each test,
// independently of SQL translation and without decimal/floating-point test intermediates.
public static class ExactProviderRegressionVectors
{
    public static IEnumerable<object[]> Divisions()
    {
        foreach (var pair in new[] { (1,2),(-1,2),(1,-2),(-1,-2),(3,2),(-3,2),(3,-2),(-3,-2),
            (6,3),(-6,3),(6,-3),(-6,-3),(0,7),(0,-7),(23,3),(-23,3) })
            yield return [new BigInteger(pair.Item1),new BigInteger(pair.Item2)];
        var power=BigInteger.Pow(10,40);
        var wide=(BigInteger.One<<4096)-1;
        foreach(var pair in new[]{(power-1,power),(power+1,power),(wide,new BigInteger(3)),
            (wide*7,wide),(wide,wide),(wide+1,wide),((BigInteger.One<<65536)-1,new BigInteger(3))})
        foreach(var nSign in new[]{1,-1})
        foreach(var dSign in new[]{1,-1})
            yield return [pair.Item1*nSign,pair.Item2*dSign];
    }

    public static IEnumerable<object[]> RationalPairs()
    {
        foreach(var pair in new[]{(1,2,true),(-1,2,true),(0,1,true),(1,3,true),(2,1,true),(-2,1,true),
            (2,4,false),(-2,4,false),(0,2,false),(0,-1,false),(1,0,false),(-1,0,false),(1,-3,false),(-1,-3,false)})
            yield return [new BigInteger(pair.Item1),new BigInteger(pair.Item2),pair.Item3];
        var n=(BigInteger.One<<4096)-1;
        yield return [n,n-2,true]; yield return [-n,n-2,true];
        yield return [n*2,(n-2)*2,false];
    }
}
