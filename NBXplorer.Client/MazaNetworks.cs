using System.Linq;
using System;

namespace NBitcoin.Maza;

// Serialization and payment networks. Chain validation belongs to Maza Core.
public sealed class MazaNetworks : NetworkSetBase
{
    public static MazaNetworks Instance { get; } = new();
    private MazaNetworks() { }
    public override string CryptoCode => "MAZA";

    protected override NetworkBuilder CreateMainnet() =>
        Build("main", "maza", 50, 9, 224, 0xdf03b5f8, 12835, 12832, 1390747675, 2091390249);
    protected override NetworkBuilder CreateTestnet() =>
        Build("test", "tmaza", 88, 188, 239, 0x01a9fe05, 11835, 11832, 1411587941, 2091634749);
    protected override NetworkBuilder CreateRegtest() =>
        Build("reg", "rmaza", 140, 19, 239, 0x5aa50ffa, 11444, 19443, 1390748221, 4);

    private static NetworkBuilder Build(string name, string hrp, byte key, byte script, byte secret,
        uint magic, int port, int rpc, uint time, uint nonce)
    {
        bool main = name == "main", reg = name == "reg";
        var genesis = Network.Main.GetGenesis();
        genesis.Header.BlockTime = DateTimeOffset.FromUnixTimeSeconds(time);
        genesis.Header.Nonce = nonce;
        genesis.Header.Bits = new Target(reg ? 0x207fffffu : 0x1e0ffff0u);
        var coinbase = genesis.Transactions[0];
        var timestamp = System.Text.Encoding.ASCII.GetBytes(
            "February 5, 2014: The Black Hills are not for sale - 1868 Is The LAW!");
        // Preserve the original CScriptNum(4) push instead of canonical OP_4.
        coinbase.Inputs[0].ScriptSig = new Script(new byte[] {4,255,255,0,29,1,4,(byte)timestamp.Length}.Concat(timestamp).ToArray());
        coinbase.Outputs[0].Value = Money.Coins(5000);
        genesis.UpdateMerkleRoot();
        return new NetworkBuilder().SetName("maza-" + name).SetUriScheme("maza")
            .SetMagic(magic).SetPort(port).SetRPCPort(rpc).SetGenesis(BitConverter.ToString(genesis.ToBytes()).Replace("-", string.Empty))
            .SetConsensus(new Consensus {
                SubsidyHalvingInterval = reg ? 150 : 950000,
                PowLimit = new Target(new uint256((reg ? "7ffff" : "00000") + new string('f',59))),
                PowTargetTimespan = TimeSpan.FromMinutes(8),
                PowTargetSpacing = TimeSpan.FromMinutes(2),
                PowAllowMinDifficultyBlocks = !main, PowNoRetargeting = reg,
                SupportSegwit = true, SupportTaproot = false
            })
            .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, [key])
            .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, [script])
            .SetBase58Bytes(Base58Type.SECRET_KEY, [secret])
            .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, main ? [4,136,178,30] : [4,53,135,207])
            .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, main ? [4,136,173,228] : [4,53,131,148])
            .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, hrp)
            .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, hrp);
    }

    public static BitcoinAddress ParseAddress(string value, Network network)
    {
        if (network?.NetworkSet != Instance || string.IsNullOrWhiteSpace(value) || value != value.Trim())
            throw new FormatException("Expected a MAZA address and explicit MAZA network");
        var address = BitcoinAddress.Create(value, network);
        if (address is not (BitcoinPubKeyAddress or BitcoinScriptAddress or BitcoinWitPubKeyAddress or BitcoinWitScriptAddress))
            throw new FormatException("Unsupported MAZA destination");
        return address;
    }
}
