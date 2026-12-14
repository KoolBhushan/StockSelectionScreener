// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Infrastructure.ExternalServices;
using Xunit;

namespace FundamentalScreener.Infrastructure.Tests;

public sealed class NseArchivesParserTests
{
    [Fact]
    public void ParseBhavdata_TrimsSpacesHandlesHyphensAndPrefersEqSeries()
    {
        const string csv = """
            SYMBOL, SERIES, DATE1, PREV_CLOSE, OPEN_PRICE, HIGH_PRICE, LOW_PRICE, LAST_PRICE, CLOSE_PRICE, AVG_PRICE, TTL_TRD_QNTY, TURNOVER_LACS, NO_OF_TRADES, DELIV_QTY, DELIV_PER
            20MICRONS, BL, 11-Dec-2026, 174.25, 175.60, 175.60, 170.50, 174.00, 172.71, 172.62, 100, 0.17, 1, -, -
            20MICRONS, EQ, 11-Dec-2026, 174.25, 175.60, 175.60, 170.50, 174.00, 172.71, 172.62, 28001, 48.34, 1458, 15726, 56.16
            21STCENMGM, BE, 11-Dec-2026, 47.90, 48.37, 49.45, 45.51, 49.45, 46.55, 46.89, 5744, 2.69, 104, -, -
            """;

        var map = NseArchivesParser.ParseBhavdata(csv);

        Assert.Equal(2, map.Count);
        var microns = map["20microns"];
        Assert.Equal("EQ", microns.Series);
        Assert.Equal(new DateOnly(2026, 12, 11), microns.TradeDate);
        Assert.Equal(172.71m, microns.ClosePrice);
        Assert.Equal(172.62m, microns.AvgPriceVwap);
        Assert.Equal(56.16m, microns.DeliveryPct);
        Assert.Equal(15726L, microns.DeliveryQty);

        var cen = map["21STCENMGM"];
        Assert.Equal("BE", cen.Series);
        Assert.Null(cen.DeliveryPct);
        Assert.Null(cen.DeliveryQty);
    }

    [Fact]
    public void ParseSecList_ParsesBandsAndDynamicFnoStocks()
    {
        const string csv = """
            Symbol,Series,Security Name,Band,Remarks
            AGASTYAEN,BE,"AGASTYA ENERGY, LIMITED",2,"-"
            INFY,EQ,INFOSYS LIMITED,No Band,"-"
            CHENNPETRO,EQ,CHENNAI PETROLEUM CORPORATION,20,"-"
            """;

        var map = NseArchivesParser.ParseSecList(csv);

        Assert.Equal(3, map.Count);
        Assert.Equal(2m, map["AGASTYAEN"].BandPct);
        Assert.False(map["AGASTYAEN"].IsDynamicBand);

        Assert.Null(map["INFY"].BandPct);
        Assert.True(map["INFY"].IsDynamicBand);

        var (low, high) = NseArchivesParser.ComputeCircuitLimits(1000m, map["CHENNPETRO"].BandPct);
        Assert.Equal(800.00m, low);
        Assert.Equal(1200.00m, high);
    }

    [Fact]
    public void ParseNifty50List_ExtractsUniqueSymbolsAndCompanyNames()
    {
        const string csv = """
            Company Name,Industry,Symbol,Series,ISIN Code
            "Mahindra & Mahindra Ltd.",Automobile,M&M,EQ,INE101A01026
            Reliance Industries Ltd.,Oil Gas & Consumable Fuels,RELIANCE,EQ,INE002A01018
            Reliance Industries Ltd.,Oil Gas & Consumable Fuels,RELIANCE,EQ,INE002A01018
            """;

        var list = NseArchivesParser.ParseNifty50List(csv);

        Assert.Equal(2, list.Count);
        Assert.Equal(("M&M", "Mahindra & Mahindra Ltd."), list[0]);
        Assert.Equal(("RELIANCE", "Reliance Industries Ltd."), list[1]);
    }
}
