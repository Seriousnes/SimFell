using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Ranking;

namespace FellowshipSim.UI.Jobs;

public sealed record RankingLine(int Place, RankRow Result, SavedRankingRow Row, IReadOnlyList<GearPiece> Pieces, bool TiesTheBest, bool HasReport);
