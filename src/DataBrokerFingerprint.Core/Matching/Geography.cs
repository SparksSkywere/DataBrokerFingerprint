using System.Globalization;

namespace DataBrokerFingerprint.Core.Matching;

public sealed record CountryInfo(string Code, string Name);

public sealed record RegionInfo(string Code, string Name);

public enum PrivacyFramework
{
    Generic,
    Gdpr,
    Ccpa,
    Pipeda,
    PrivacyAct,
    Lgpd,
    Popia
}

/// <summary>
/// ISO 3166-1 countries, common subdivisions, and which privacy letter to offer.
/// </summary>
public static class Geography
{
    public static IReadOnlyList<CountryInfo> Countries { get; } = ParseCountries();

    public static string DefaultCountryCode()
    {
        try
        {
            var culture = CultureInfo.CurrentCulture;
            if (!culture.IsNeutralCulture && !Equals(culture, CultureInfo.InvariantCulture))
            {
                var code = new System.Globalization.RegionInfo(culture.Name).TwoLetterISORegionName;
                var normalized = NormalizeCountry(code);
                if (normalized.Length == 2)
                    return normalized;
            }
        }
        catch (Exception)
        {
            // Fall through to US.
        }

        return "US";
    }

    public static string NormalizeCountry(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";

        var trimmed = value.Trim();
        if (trimmed.Equals("UK", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("Great Britain", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("Britain", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("England", StringComparison.OrdinalIgnoreCase))
            return "GB";
        if (trimmed.Equals("USA", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("America", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("United States of America", StringComparison.OrdinalIgnoreCase))
            return "US";
        if (trimmed.Equals("UAE", StringComparison.OrdinalIgnoreCase))
            return "AE";
        if (trimmed.Equals("South Korea", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("Korea", StringComparison.OrdinalIgnoreCase))
            return "KR";
        if (trimmed.Equals("Russia", StringComparison.OrdinalIgnoreCase))
            return "RU";
        if (trimmed.Equals("Vietnam", StringComparison.OrdinalIgnoreCase))
            return "VN";
        if (trimmed.Equals("Czech Republic", StringComparison.OrdinalIgnoreCase))
            return "CZ";
        if (trimmed.Equals("Ivory Coast", StringComparison.OrdinalIgnoreCase))
            return "CI";

        if (trimmed.Length == 2 && ByCode.ContainsKey(trimmed))
            return trimmed.ToUpperInvariant();

        foreach (var country in Countries)
        {
            if (country.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase)
                || country.Name.Replace(" and ", " & ", StringComparison.OrdinalIgnoreCase)
                    .Equals(trimmed, StringComparison.OrdinalIgnoreCase))
                return country.Code;
        }

        return trimmed.Length == 2 ? trimmed.ToUpperInvariant() : trimmed;
    }

    public static string CountryName(string? value)
    {
        var code = NormalizeCountry(value);
        return ByCode.TryGetValue(code, out var name) ? name : (string.IsNullOrWhiteSpace(value) ? "" : value.Trim());
    }

    public static IReadOnlyList<RegionInfo> Regions(string? country)
    {
        var code = NormalizeCountry(country);
        return code.Length == 0
            ? []
            : SubdivisionMap.TryGetValue(code, out var list) ? list : [];
    }

    public static string NormalizeRegion(string? country, string? region)
    {
        if (string.IsNullOrWhiteSpace(region))
            return "";

        var trimmed = region.Trim();
        var list = Regions(country);
        if (list.Count == 0)
            return trimmed;

        foreach (var item in list)
        {
            if (item.Code.Equals(trimmed, StringComparison.OrdinalIgnoreCase)
                || item.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
                return item.Code;
        }

        return trimmed;
    }

    public static string RegionName(string? country, string? region)
    {
        if (string.IsNullOrWhiteSpace(region))
            return "";

        var code = NormalizeRegion(country, region);
        foreach (var item in Regions(country))
        {
            if (item.Code.Equals(code, StringComparison.OrdinalIgnoreCase))
                return item.Name;
        }

        return region.Trim();
    }

    public static bool IsNanp(string? country)
    {
        var code = NormalizeCountry(country);
        if (code.Length == 0)
            return true;
        return Nanp.Contains(code);
    }

    public static PrivacyFramework Framework(string? country) =>
        NormalizeCountry(country) switch
        {
            "US" => PrivacyFramework.Ccpa,
            "CA" => PrivacyFramework.Pipeda,
            "AU" or "NZ" => PrivacyFramework.PrivacyAct,
            "BR" => PrivacyFramework.Lgpd,
            "ZA" => PrivacyFramework.Popia,
            var c when Gdpr.Contains(c) => PrivacyFramework.Gdpr,
            _ => PrivacyFramework.Generic
        };

    private static readonly HashSet<string> Nanp = new(StringComparer.OrdinalIgnoreCase)
    {
        "US", "CA", "AS", "GU", "MP", "PR", "VI", "UM",
        "AG", "AI", "BB", "BM", "BS", "DM", "DO", "GD", "JM", "KN", "KY", "LC", "MS", "SX", "TC", "TT", "VC", "VG"
    };

    private static readonly HashSet<string> Gdpr = new(StringComparer.OrdinalIgnoreCase)
    {
        "AT", "BE", "BG", "HR", "CY", "CZ", "DK", "EE", "FI", "FR", "DE", "GR", "HU", "IE", "IT",
        "LV", "LT", "LU", "MT", "NL", "PL", "PT", "RO", "SK", "SI", "ES", "SE",
        "IS", "LI", "NO", "GB", "CH", "GI"
    };

    private static readonly Dictionary<string, string> ByCode =
        Countries.ToDictionary(static c => c.Code, static c => c.Name, StringComparer.OrdinalIgnoreCase);

    private static IReadOnlyList<CountryInfo> ParseCountries()
    {
        var list = new List<CountryInfo>(250);
        foreach (var line in CountryTable.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var split = line.IndexOf(' ');
            if (split < 2)
                continue;
            list.Add(new CountryInfo(line[..split].ToUpperInvariant(), line[(split + 1)..]));
        }

        return list;
    }

    private const string CountryTable =
        """
        AF Afghanistan
        AL Albania
        DZ Algeria
        AS American Samoa
        AD Andorra
        AO Angola
        AI Anguilla
        AQ Antarctica
        AG Antigua and Barbuda
        AR Argentina
        AM Armenia
        AW Aruba
        AU Australia
        AT Austria
        AZ Azerbaijan
        BS Bahamas
        BH Bahrain
        BD Bangladesh
        BB Barbados
        BY Belarus
        BE Belgium
        BZ Belize
        BJ Benin
        BM Bermuda
        BT Bhutan
        BO Bolivia
        BQ Bonaire
        BA Bosnia and Herzegovina
        BW Botswana
        BV Bouvet Island
        BR Brazil
        IO British Indian Ocean Territory
        VG British Virgin Islands
        BN Brunei
        BG Bulgaria
        BF Burkina Faso
        BI Burundi
        CV Cabo Verde
        KH Cambodia
        CM Cameroon
        CA Canada
        KY Cayman Islands
        CF Central African Republic
        TD Chad
        CL Chile
        CN China
        CX Christmas Island
        CC Cocos Islands
        CO Colombia
        KM Comoros
        CG Congo
        CD Congo (DRC)
        CK Cook Islands
        CR Costa Rica
        CI Côte d'Ivoire
        HR Croatia
        CU Cuba
        CW Curaçao
        CY Cyprus
        CZ Czechia
        DK Denmark
        DJ Djibouti
        DM Dominica
        DO Dominican Republic
        EC Ecuador
        EG Egypt
        SV El Salvador
        GQ Equatorial Guinea
        ER Eritrea
        EE Estonia
        SZ Eswatini
        ET Ethiopia
        FK Falkland Islands
        FO Faroe Islands
        FJ Fiji
        FI Finland
        FR France
        GF French Guiana
        PF French Polynesia
        TF French Southern Territories
        GA Gabon
        GM Gambia
        GE Georgia
        DE Germany
        GH Ghana
        GI Gibraltar
        GR Greece
        GL Greenland
        GD Grenada
        GP Guadeloupe
        GU Guam
        GT Guatemala
        GG Guernsey
        GN Guinea
        GW Guinea-Bissau
        GY Guyana
        HT Haiti
        HM Heard Island and McDonald Islands
        HN Honduras
        HK Hong Kong
        HU Hungary
        IS Iceland
        IN India
        ID Indonesia
        IR Iran
        IQ Iraq
        IE Ireland
        IM Isle of Man
        IL Israel
        IT Italy
        JM Jamaica
        JP Japan
        JE Jersey
        JO Jordan
        KZ Kazakhstan
        KE Kenya
        KI Kiribati
        XK Kosovo
        KW Kuwait
        KG Kyrgyzstan
        LA Laos
        LV Latvia
        LB Lebanon
        LS Lesotho
        LR Liberia
        LY Libya
        LI Liechtenstein
        LT Lithuania
        LU Luxembourg
        MO Macao
        MG Madagascar
        MW Malawi
        MY Malaysia
        MV Maldives
        ML Mali
        MT Malta
        MH Marshall Islands
        MQ Martinique
        MR Mauritania
        MU Mauritius
        YT Mayotte
        MX Mexico
        FM Micronesia
        MD Moldova
        MC Monaco
        MN Mongolia
        ME Montenegro
        MS Montserrat
        MA Morocco
        MZ Mozambique
        MM Myanmar
        NA Namibia
        NR Nauru
        NP Nepal
        NL Netherlands
        NC New Caledonia
        NZ New Zealand
        NI Nicaragua
        NE Niger
        NG Nigeria
        NU Niue
        NF Norfolk Island
        KP North Korea
        MK North Macedonia
        MP Northern Mariana Islands
        NO Norway
        OM Oman
        PK Pakistan
        PW Palau
        PS Palestine
        PA Panama
        PG Papua New Guinea
        PY Paraguay
        PE Peru
        PH Philippines
        PN Pitcairn
        PL Poland
        PT Portugal
        PR Puerto Rico
        QA Qatar
        RE Réunion
        RO Romania
        RU Russia
        RW Rwanda
        BL Saint Barthélemy
        SH Saint Helena
        KN Saint Kitts and Nevis
        LC Saint Lucia
        MF Saint Martin
        PM Saint Pierre and Miquelon
        VC Saint Vincent and the Grenadines
        WS Samoa
        SM San Marino
        ST Sao Tome and Principe
        SA Saudi Arabia
        SN Senegal
        RS Serbia
        SC Seychelles
        SL Sierra Leone
        SG Singapore
        SX Sint Maarten
        SK Slovakia
        SI Slovenia
        SB Solomon Islands
        SO Somalia
        ZA South Africa
        GS South Georgia
        KR South Korea
        SS South Sudan
        ES Spain
        LK Sri Lanka
        SD Sudan
        SR Suriname
        SJ Svalbard and Jan Mayen
        SE Sweden
        CH Switzerland
        SY Syria
        TW Taiwan
        TJ Tajikistan
        TZ Tanzania
        TH Thailand
        TL Timor-Leste
        TG Togo
        TK Tokelau
        TO Tonga
        TT Trinidad and Tobago
        TN Tunisia
        TR Türkiye
        TM Turkmenistan
        TC Turks and Caicos Islands
        TV Tuvalu
        UG Uganda
        UA Ukraine
        AE United Arab Emirates
        GB United Kingdom
        US United States
        UM U.S. Outlying Islands
        VI U.S. Virgin Islands
        UY Uruguay
        UZ Uzbekistan
        VA Vatican City
        VE Venezuela
        VN Vietnam
        VU Vanuatu
        WF Wallis and Futuna
        EH Western Sahara
        YE Yemen
        ZM Zambia
        ZW Zimbabwe
        """;

    private static readonly Dictionary<string, IReadOnlyList<RegionInfo>> SubdivisionMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["US"] = ParseRegions("""
                AL Alabama
                AK Alaska
                AZ Arizona
                AR Arkansas
                CA California
                CO Colorado
                CT Connecticut
                DE Delaware
                DC District of Columbia
                FL Florida
                GA Georgia
                HI Hawaii
                ID Idaho
                IL Illinois
                IN Indiana
                IA Iowa
                KS Kansas
                KY Kentucky
                LA Louisiana
                ME Maine
                MD Maryland
                MA Massachusetts
                MI Michigan
                MN Minnesota
                MS Mississippi
                MO Missouri
                MT Montana
                NE Nebraska
                NV Nevada
                NH New Hampshire
                NJ New Jersey
                NM New Mexico
                NY New York
                NC North Carolina
                ND North Dakota
                OH Ohio
                OK Oklahoma
                OR Oregon
                PA Pennsylvania
                RI Rhode Island
                SC South Carolina
                SD South Dakota
                TN Tennessee
                TX Texas
                UT Utah
                VT Vermont
                VA Virginia
                WA Washington
                WV West Virginia
                WI Wisconsin
                WY Wyoming
                """),
            ["CA"] = ParseRegions("""
                AB Alberta
                BC British Columbia
                MB Manitoba
                NB New Brunswick
                NL Newfoundland and Labrador
                NT Northwest Territories
                NS Nova Scotia
                NU Nunavut
                ON Ontario
                PE Prince Edward Island
                QC Quebec
                SK Saskatchewan
                YT Yukon
                """),
            ["AU"] = ParseRegions("""
                ACT Australian Capital Territory
                NSW New South Wales
                NT Northern Territory
                QLD Queensland
                SA South Australia
                TAS Tasmania
                VIC Victoria
                WA Western Australia
                """),
            ["GB"] = ParseRegions("""
                ENG England
                NIR Northern Ireland
                SCT Scotland
                WLS Wales
                """),
            ["IE"] = ParseRegions("""
                CW Carlow
                CN Cavan
                CE Clare
                CO Cork
                DL Donegal
                D Dublin
                G Galway
                KY Kerry
                KE Kildare
                KK Kilkenny
                LS Laois
                LM Leitrim
                LK Limerick
                LD Longford
                LH Louth
                MO Mayo
                MH Meath
                MN Monaghan
                OY Offaly
                RN Roscommon
                SO Sligo
                TA Tipperary
                WD Waterford
                WH Westmeath
                WX Wexford
                WW Wicklow
                """),
            ["NZ"] = ParseRegions("""
                AUK Auckland
                BOP Bay of Plenty
                CAN Canterbury
                GIS Gisborne
                HKB Hawke's Bay
                MWT Manawatū-Whanganui
                MBH Marlborough
                NSN Nelson
                NTL Northland
                OTA Otago
                STL Southland
                TKI Taranaki
                TAS Tasman
                WKO Waikato
                WGN Wellington
                WTC West Coast
                """),
            ["DE"] = ParseRegions("""
                BW Baden-Württemberg
                BY Bavaria
                BE Berlin
                BB Brandenburg
                HB Bremen
                HH Hamburg
                HE Hesse
                MV Mecklenburg-Vorpommern
                NI Lower Saxony
                NW North Rhine-Westphalia
                RP Rhineland-Palatinate
                SL Saarland
                SN Saxony
                ST Saxony-Anhalt
                SH Schleswig-Holstein
                TH Thuringia
                """),
            ["FR"] = ParseRegions("""
                ARA Auvergne-Rhône-Alpes
                BFC Bourgogne-Franche-Comté
                BRE Brittany
                CVL Centre-Val de Loire
                COR Corsica
                GES Grand Est
                HDF Hauts-de-France
                IDF Île-de-France
                NOR Normandy
                NAQ Nouvelle-Aquitaine
                OCC Occitanie
                PDL Pays de la Loire
                PAC Provence-Alpes-Côte d'Azur
                """),
            ["ES"] = ParseRegions("""
                AN Andalusia
                AR Aragon
                AS Asturias
                IB Balearic Islands
                PV Basque Country
                CN Canary Islands
                CB Cantabria
                CL Castile and León
                CM Castilla-La Mancha
                CT Catalonia
                EX Extremadura
                GA Galicia
                MD Madrid
                MC Murcia
                NC Navarre
                RI La Rioja
                VC Valencia
                """),
            ["IT"] = ParseRegions("""
                ABR Abruzzo
                BAS Basilicata
                CAL Calabria
                CAM Campania
                EMR Emilia-Romagna
                FVG Friuli-Venezia Giulia
                LAZ Lazio
                LIG Liguria
                LOM Lombardy
                MAR Marche
                MOL Molise
                PAB Bolzano
                PAT Trento
                PIE Piedmont
                PUG Apulia
                SAR Sardinia
                SIC Sicily
                TOS Tuscany
                UMB Umbria
                VDA Aosta Valley
                VEN Veneto
                """),
            ["NL"] = ParseRegions("""
                DR Drenthe
                FL Flevoland
                FR Friesland
                GE Gelderland
                GR Groningen
                LI Limburg
                NB North Brabant
                NH North Holland
                OV Overijssel
                UT Utrecht
                ZE Zeeland
                ZH South Holland
                """),
            ["BE"] = ParseRegions("""
                VAN Antwerp
                WBR Walloon Brabant
                BRU Brussels
                WHT Hainaut
                VLI Limburg
                WLG Liège
                VOV East Flanders
                WNA Namur
                VBR Flemish Brabant
                VWV West Flanders
                """),
            ["AT"] = ParseRegions("""
                1 Burgenland
                2 Carinthia
                3 Lower Austria
                4 Upper Austria
                5 Salzburg
                6 Styria
                7 Tyrol
                8 Vorarlberg
                9 Vienna
                """),
            ["CH"] = ParseRegions("""
                AG Aargau
                AR Appenzell Ausserrhoden
                AI Appenzell Innerrhoden
                BL Basel-Landschaft
                BS Basel-Stadt
                BE Bern
                FR Fribourg
                GE Geneva
                GL Glarus
                GR Graubünden
                JU Jura
                LU Lucerne
                NE Neuchâtel
                NW Nidwalden
                OW Obwalden
                SG St. Gallen
                SH Schaffhausen
                SZ Schwyz
                SO Solothurn
                TG Thurgau
                TI Ticino
                UR Uri
                VS Valais
                VD Vaud
                ZG Zug
                ZH Zurich
                """),
            ["PL"] = ParseRegions("""
                DS Lower Silesian
                KP Kuyavian-Pomeranian
                LU Lublin
                LB Lubusz
                LD Łódź
                MA Lesser Poland
                MZ Masovian
                OP Opole
                PK Subcarpathian
                PD Podlaskie
                PM Pomeranian
                SL Silesian
                SK Holy Cross
                WN Warmian-Masurian
                WP Greater Poland
                ZP West Pomeranian
                """),
            ["IN"] = ParseRegions("""
                AN Andaman and Nicobar
                AP Andhra Pradesh
                AR Arunachal Pradesh
                AS Assam
                BR Bihar
                CH Chandigarh
                CT Chhattisgarh
                DL Delhi
                GA Goa
                GJ Gujarat
                HR Haryana
                HP Himachal Pradesh
                JK Jammu and Kashmir
                JH Jharkhand
                KA Karnataka
                KL Kerala
                LA Ladakh
                LD Lakshadweep
                MP Madhya Pradesh
                MH Maharashtra
                MN Manipur
                ML Meghalaya
                MZ Mizoram
                NL Nagaland
                OR Odisha
                PY Puducherry
                PB Punjab
                RJ Rajasthan
                SK Sikkim
                TN Tamil Nadu
                TG Telangana
                TR Tripura
                UP Uttar Pradesh
                UT Uttarakhand
                WB West Bengal
                """),
            ["BR"] = ParseRegions("""
                AC Acre
                AL Alagoas
                AP Amapá
                AM Amazonas
                BA Bahia
                CE Ceará
                DF Distrito Federal
                ES Espírito Santo
                GO Goiás
                MA Maranhão
                MT Mato Grosso
                MS Mato Grosso do Sul
                MG Minas Gerais
                PA Pará
                PB Paraíba
                PR Paraná
                PE Pernambuco
                PI Piauí
                RJ Rio de Janeiro
                RN Rio Grande do Norte
                RS Rio Grande do Sul
                RO Rondônia
                RR Roraima
                SC Santa Catarina
                SP São Paulo
                SE Sergipe
                TO Tocantins
                """),
            ["MX"] = ParseRegions("""
                AGU Aguascalientes
                BCN Baja California
                BCS Baja California Sur
                CAM Campeche
                CHP Chiapas
                CHH Chihuahua
                COA Coahuila
                COL Colima
                CMX Mexico City
                DUR Durango
                GUA Guanajuato
                GRO Guerrero
                HID Hidalgo
                JAL Jalisco
                MEX México
                MIC Michoacán
                MOR Morelos
                NAY Nayarit
                NLE Nuevo León
                OAX Oaxaca
                PUE Puebla
                QUE Querétaro
                ROO Quintana Roo
                SLP San Luis Potosí
                SIN Sinaloa
                SON Sonora
                TAB Tabasco
                TAM Tamaulipas
                TLA Tlaxcala
                VER Veracruz
                YUC Yucatán
                ZAC Zacatecas
                """),
            ["ZA"] = ParseRegions("""
                EC Eastern Cape
                FS Free State
                GT Gauteng
                KZN KwaZulu-Natal
                LP Limpopo
                MP Mpumalanga
                NW North West
                NC Northern Cape
                WC Western Cape
                """),
            ["JP"] = ParseRegions("""
                01 Hokkaido
                02 Aomori
                03 Iwate
                04 Miyagi
                05 Akita
                06 Yamagata
                07 Fukushima
                08 Ibaraki
                09 Tochigi
                10 Gunma
                11 Saitama
                12 Chiba
                13 Tokyo
                14 Kanagawa
                15 Niigata
                16 Toyama
                17 Ishikawa
                18 Fukui
                19 Yamanashi
                20 Nagano
                21 Gifu
                22 Shizuoka
                23 Aichi
                24 Mie
                25 Shiga
                26 Kyoto
                27 Osaka
                28 Hyogo
                29 Nara
                30 Wakayama
                31 Tottori
                32 Shimane
                33 Okayama
                34 Hiroshima
                35 Yamaguchi
                36 Tokushima
                37 Kagawa
                38 Ehime
                39 Kochi
                40 Fukuoka
                41 Saga
                42 Nagasaki
                43 Kumamoto
                44 Oita
                45 Miyazaki
                46 Kagoshima
                47 Okinawa
                """)
        };

    private static IReadOnlyList<RegionInfo> ParseRegions(string table)
    {
        var list = new List<RegionInfo>();
        foreach (var line in table.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var split = line.IndexOf(' ');
            if (split < 1)
                continue;
            list.Add(new RegionInfo(line[..split].ToUpperInvariant(), line[(split + 1)..]));
        }

        return list;
    }
}
