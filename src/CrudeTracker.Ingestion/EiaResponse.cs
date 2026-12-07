namespace CrudeTracker.Ingestion;

record EiaResponse(EiaData Response); //response is what its called eiadata is what it is
record EiaData(List<EiaRow> Data);
record EiaRow(string Period, decimal Value, string Series);