using DtHub.Core.Adb;

namespace DtHub.Tests.Adb;

public class MdnsServiceTests
{
    [Fact]
    public void Aucune_annonce_se_resume_par_un_tiret()
    {
        Assert.Equal("-", MdnsService.Summarize([]));
    }

    [Fact]
    public void Le_resume_ne_depend_pas_de_l_ordre_rendu_par_adb()
    {
        MdnsService connect = new("adb-97367149-zDz1rx", MdnsService.ConnectType, "192.168.1.204", 41234);
        MdnsService pairing = new("adb-97367149-zDz1rx", MdnsService.PairingType, "192.168.1.204", 37011);

        var summary = MdnsService.Summarize([connect, pairing]);

        Assert.Equal(
            "adb-97367149-zDz1rx appairage 192.168.1.204:37011, adb-97367149-zDz1rx connexion 192.168.1.204:41234",
            summary);
        Assert.Equal(summary, MdnsService.Summarize([pairing, connect]));
    }
}
