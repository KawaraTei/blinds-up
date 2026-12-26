namespace BlindsUp.Domain {
    public interface IBlindStructureRepository {
        BlindStructureLibrary Load();
        void Save(BlindStructureLibrary library);
    }
}
