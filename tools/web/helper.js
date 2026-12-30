import {work} from './solver.js'
onmessage = event => work(event.data)
