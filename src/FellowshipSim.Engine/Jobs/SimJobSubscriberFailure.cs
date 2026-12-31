using System.Reflection;

namespace FellowshipSim.Engine.Jobs;

public sealed record SimJobSubscriberFailure(SimJob Job, MethodInfo Subscriber, Exception Exception);
