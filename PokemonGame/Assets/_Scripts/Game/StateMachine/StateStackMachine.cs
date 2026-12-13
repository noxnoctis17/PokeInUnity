using System.Collections.Generic;
using NoxNoctisDev.StateMachine;
using UnityEngine;

public class StateStackMachine<T>
{
    public State<T> CurrentState { get; private set; }
    public Stack<State<T>> StateStack { get; private set; }
    private T _owner;

    public StateStackMachine( T owner )
    {
        _owner = owner;
        StateStack = new Stack<State<T>>();
    }

    public void Push( State<T> newState )
    {
        if( CurrentState != null )
            CurrentState.PauseState();

        StateStack.Push( newState );

        CurrentState = newState;
        CurrentState.EnterState( _owner );
    }

    public void Pop()
    {
        if( StateStack?.Count <= 0 )
        {
            Debug.LogError( $"Tried popping from an empty stack!" );
            CurrentState = null;
            return;
        }

        StateStack.Pop();
        CurrentState.ExitState();

        if( StateStack?.Count > 0 && StateStack.Peek() != null )
        {
            CurrentState = StateStack.Peek();
            CurrentState.ResumeState();
        }
        else
            CurrentState = null;
    }

    public void ChangeState( State<T> newState )
    {
        StateStack.Pop().ExitState();
        CurrentState = newState;
        Push( CurrentState );
    }

    public void Update()
    {
        CurrentState.UpdateState();
    }

    public void ClearStack()
    {
        StateStack.Clear();
    }
}

public class PlainStateStackMachine<T>
{
    public PlainState<T> CurrentState { get; private set; }
    public Stack<PlainState<T>> StateStack { get; private set; }
    private T _owner;

    public PlainStateStackMachine( T owner )
    {
        _owner = owner;
        StateStack = new Stack<PlainState<T>>();
    }

    public void Push( PlainState<T> newState )
    {
        StateStack.Push( newState );

        if( CurrentState != null )
            CurrentState.PauseState();

        CurrentState = newState;
        CurrentState.EnterState( _owner );
    }

    public void Pop()
    {
        StateStack.Pop();
        CurrentState.ExitState();

        if( StateStack.Peek() != null)
        {
            CurrentState = StateStack.Peek();
            CurrentState.ResumeState();
        }
    }

    public void ChangeState( PlainState<T> newState )
    {
        StateStack.Pop().ExitState();
        CurrentState = newState;
        Push( CurrentState );
    }

    public void Update()
    {
        CurrentState.UpdateState();
    }

    public void ClearStack()
    {
        StateStack.Clear();
    }
}
