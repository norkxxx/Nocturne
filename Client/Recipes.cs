namespace Nocturne
{
    public static class Recipes
    {
        public static (int parent, string slot, string tpl)[] For(int member)
        {
            switch (member)
            {
                case 0:
                    return new (int, string, string)[]{
(-1,"","606587252535c57a13424cfd"), // Mk47
(0,"mod_pistol_grip","57af48872459771f0b2ebf11"), // OMRG FDE
(0,"mod_magazine","59d625f086f774661516605d"), // AK55
(0,"mod_reciever","606587a88900dc2d9a55b659"), // Mk47 Resolute
(3,"mod_scope","5c0a2cec0db834001b7ce47d"), // HHS-1 Tan
(3,"mod_barrel","60658776f2cb2e02a42ace2b"), // Mk47 254mm
(5,"mod_muzzle","5dfa3cd1b33c0951220c079b"), // KAC QDC
(5,"mod_gas_block","6065dc8a132d4d12c81fd8e3"), // CMMG
(3,"mod_handguard","6065880c132d4d12c81fd8da"), // MK3 RML9
(8,"mod_foregrip","5b7be4895acfc400170e2dd5"), // M-LOK 4.1"
(9,"mod_foregrip","5fce0cf655375d18a253eff0"), // RVG FDE
(8,"mod_sight_front","5c17804b2e2216152006c02f"), // KAC FS
(3,"mod_sight_rear","5c1780312e221602b66cc189"), // KAC RS
(0,"mod_stock_001","5d120a10d7ad1a4e1026ba85"), // ACE SOCOM
(13,"mod_stock","5d120a28d7ad1a1c8962e295"), // ACE pad
(0,"mod_charge","606587bd6d0bd7580617bacc"), // Mk47 Ambi
(6,"mod_muzzle","5dfa3d2b0dee1b22f862eade"), // PRS QDC
};
                case 1:
                    return new (int, string, string)[]{
(-1,"","606587252535c57a13424cfd"), // Mk47
(0,"mod_pistol_grip","57af48872459771f0b2ebf11"), // OMRG FDE
(0,"mod_magazine","59d625f086f774661516605d"), // AK55
(0,"mod_reciever","606587a88900dc2d9a55b659"), // Mk47 Resolute
(3,"mod_scope","558022b54bdc2dac148b458d"), // EXPS3-0
(3,"mod_barrel","60658776f2cb2e02a42ace2b"), // Mk47 254mm
(5,"mod_muzzle","5dfa3cd1b33c0951220c079b"), // KAC QDC
(5,"mod_gas_block","6065dc8a132d4d12c81fd8e3"), // CMMG
(3,"mod_handguard","6065880c132d4d12c81fd8da"), // MK3 RML9
(8,"mod_foregrip","5b7be4895acfc400170e2dd5"), // M-LOK 4.1"
(9,"mod_foregrip","5fce0cf655375d18a253eff0"), // RVG FDE
(8,"mod_sight_front","5c17804b2e2216152006c02f"), // KAC FS
(3,"mod_sight_rear","5c1780312e221602b66cc189"), // KAC RS
(0,"mod_stock_001","5d120a10d7ad1a4e1026ba85"), // ACE SOCOM
(13,"mod_stock","5d120a28d7ad1a1c8962e295"), // ACE pad
(0,"mod_charge","606587bd6d0bd7580617bacc"), // Mk47 Ambi
(6,"mod_muzzle","5dfa3d2b0dee1b22f862eade"), // PRS QDC
};
                case 2:
                    return new (int, string, string)[]{
(-1,"","674fe9a75e51f1c47c04ec23"), // Saiga-12K FA
(0,"mod_handguard","674fe57721a9aa6be6045b96"), // Titan Quad Rail
(1,"mod_foregrip","5c87ca002e221600114cb150"), // KAC VFG
(1,"mod_mount","674fe89a4472d471fb0f07d8"), // Titan QRTC
(3,"mod_sight_front","674fe8dd362ea1f88b0e2792"), // Chaos FS
(3,"mod_mount","674fe8b9362ea1f88b0e278d"), // Titan TR
(5,"mod_scope","616584766ef05c2ce828ef57"), // QRP2
(6,"mod_scope","5c7d560b2e22160bc12c6139"), // SS
(7,"mod_scope","5c7d55de2e221644f31bff68"), // CompM4
(5,"mod_sight_rear","674fe8cf4472d471fb0f07df"), // Chaos RS
(0,"mod_muzzle","59fb137a86f7740adb646af1"), // MClaw
(0,"mod_pistol_grip","651580dc71a4f10aec4b6056"), // SG-M2
(0,"mod_reciever","676017fe8cfeeba9f707c8d6"), // SOK-12 ZC
(0,"mod_stock","5cf50fc5d7f00c056c53f83c"), // AKTS AK74
(13,"mod_stock","5947c73886f7747701588af5"), // BUS
(0,"mod_magazine","674fe8f6f34d761ab8020cc8"), // MD Arms
};
                case 3:
                    return new (int, string, string)[]{
(-1,"","64637076203536ad5600c990"), // PKM
(0,"mod_pistolgrip","646371779f5f0ea59a04c204"), // PK
(0,"mod_barrel","646371faf2404ab67905c8e9"), // PKM 658mm
(2,"mod_muzzle","6492ef63cfcf7c89e701abf1"), // DTK-1P
(0,"mod_magazine","646372518610c40fc20204e8"), // PK
(0,"mod_stock","6492d7847363b8a52206bc52"), // PT-2
(5,"mod_pistolgrip_000","5649ade84bdc2d1b2b8b4587"), // AK-74 poly
(0,"mod_sight_rear","6492fb8253acae0af00a29b6"), // PK RS
(0,"mod_handguard","6491c6f6ef312a876705191b"), // B-50
(8,"mod_foregrip","5c1cd46f2e22164bef5cfedb"), // B-25U RK-1
(8,"mod_mount","6492c6dd60fdb10a020621a2"), // B50 16
(10,"mod_scope","58491f3324597764bc48fa02"), // XPS3-0
};
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(member));
            }
        }
    }
}
