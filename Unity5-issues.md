All issues resolved:
- CS1501: Replaced 2-argument `Object.Instantiate(template, container)` with 1-argument `Object.Instantiate(template)` followed by `transform.SetParent(container, false)` for Unity 5.3 compatibility.
- CS1061: Removed invalid `bv.ClickedSignal.RemoveAllListeners()` call and replaced with `bv.ClickedSignal = new Signal()` before attaching listener.
