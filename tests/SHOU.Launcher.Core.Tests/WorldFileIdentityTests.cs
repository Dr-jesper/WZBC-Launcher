using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SHOU.Launcher.Core.Instances;

namespace SHOU.Launcher.Core.Tests;

[TestClass]
public sealed class WorldFileIdentityTests
{
    // Both Mac architectures must end up with the 64-bit-inode struct stat: arm64 through
    // plain lstat/fstat, x86_64 only through lstat$INODE64/fstat$INODE64.
    [TestMethod]
    public void IntelMacUsesInode64SymbolsAndArmKeepsPlainOnes()
    {
        Assert.IsTrue(WorldFileIdentity.UsesDarwinInode64Variants(Architecture.X64));
        Assert.IsFalse(WorldFileIdentity.UsesDarwinInode64Variants(Architecture.Arm64));
    }

    [TestMethod]
    public void DarwinStat64RegularFileFieldsAreReadFromTheirOffsets()
    {
        var bytes = Stat64(mode: 0x81a4, links: 1, inode: 0x1122334455667788, size: 4096);
        var identity = WorldFileIdentity.Darwin(bytes);
        Assert.IsFalse(identity.Directory);
        Assert.AreEqual(0x01000004UL, identity.Device);
        Assert.AreEqual(0x1122334455667788UL, identity.Index);
        Assert.AreEqual(1u, identity.Links);
        Assert.AreEqual(4096L, identity.Size);
        Assert.AreEqual(1_700_000_000L, identity.WriteSeconds);
        Assert.AreEqual(123L, identity.WriteNanoseconds);
        Assert.AreEqual(1_700_000_100L, identity.ChangeSeconds);
        Assert.AreEqual(456L, identity.ChangeNanoseconds);
    }

    [TestMethod]
    public void DarwinStat64DirectoriesAllowLinksAndOtherTypesAreRejected()
    {
        var directory = WorldFileIdentity.Darwin(Stat64(mode: 0x41ed, links: 5, inode: 42, size: 160));
        Assert.IsTrue(directory.Directory);
        Assert.AreEqual(0L, directory.Size);
        Assert.ThrowsExactly<IOException>(() => WorldFileIdentity.Darwin(Stat64(mode: 0xa1ff, links: 1, inode: 43, size: 7)));
        Assert.ThrowsExactly<IOException>(() => WorldFileIdentity.Darwin(Stat64(mode: 0x81a4, links: 2, inode: 44, size: 7)));
    }

    [TestMethod]
    public void LegacyIno32LayoutIsNotMistakenForStat64()
    {
        // Plain x86_64 lstat output: dev(4) ino(4) mode(2)@8 nlink(2)@10. Parsed as stat64 the mode
        // comes from the inode bytes, which is the CI failure this guards against.
        var legacy = new byte[256];
        BinaryPrimitives.WriteUInt32LittleEndian(legacy, 0x01000004);
        BinaryPrimitives.WriteUInt32LittleEndian(legacy.AsSpan(4), 0x00020001);
        BinaryPrimitives.WriteUInt16LittleEndian(legacy.AsSpan(8), 0x81a4);
        BinaryPrimitives.WriteUInt16LittleEndian(legacy.AsSpan(10), 1);
        Assert.ThrowsExactly<IOException>(() => WorldFileIdentity.Darwin(legacy));
    }

    [TestMethod]
    public void HostIdentityReportsRealFileSizeAndDirectoryType()
    {
        var root = Path.Combine(TestFiles.Root(), "world-identity", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var file = Path.Combine(root, "level.dat");
            File.WriteAllBytes(file, new byte[1234]);
            var identity = WorldFileIdentity.AtPath(file);
            Assert.IsFalse(identity.Directory);
            Assert.AreEqual(1u, identity.Links);
            Assert.AreEqual(1234L, identity.Size);
            Assert.IsTrue(identity.SameNode(WorldFileIdentity.AtPath(file)));
            Assert.IsTrue(WorldFileIdentity.AtPath(root).Directory);
        }
        finally { Directory.Delete(root, true); }
    }

    private static byte[] Stat64(ushort mode, ushort links, ulong inode, long size)
    {
        var bytes = new byte[256];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, 0x01000004);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(4), mode);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(6), links);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes.AsSpan(8), inode);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(48), 1_700_000_000);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(56), 123);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(64), 1_700_000_100);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(72), 456);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(96), size);
        return bytes;
    }
}
