using System;
using Tensorflow;
using Tensorflow.Keras;
using Tensorflow.Keras.Engine;

namespace Kepri.ML.RLModels;

public class KepriRLAgent
{
    private readonly IModel _model;
    private readonly int _stateSize = 6;
    private readonly int _actionSize = 3;

    public KepriRLAgent()
    {
        _model = BuildModel();
    }

    private IModel BuildModel()
    {
        return _model; 
    }
}
